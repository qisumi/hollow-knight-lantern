package main

import (
	"bytes"
	"errors"
	"flag"
	"fmt"
	"os"
	"path/filepath"
	"strconv"
)

const deckVersion = "1.4.1"

func state(p *plan) string {
	switch {
	case p.installed == 0:
		return "尚未安装手札"
	case p.installed != 3:
		return "手札安装不完整"
	case p.upgradeFrom != "":
		return "已安装 " + p.upgradeFrom
	default:
		return "已安装 " + deckVersion
	}
}

func options(p *plan) []choice {
	var list []choice
	switch {
	case p.installed == 0:
		list = append(list, choice{"install", "安装 " + deckVersion})
	case p.installed != 3:
		list = append(list, choice{"install", "修复为 " + deckVersion})
	case p.upgradeFrom != "":
		list = append(list, choice{"install", "升级至 " + deckVersion})
	default:
		list = append(list, choice{"done", "检查完成，退出"})
		if previous() != nil {
			list = append(list, choice{"rollback", "回退到 1.4.0"})
		}
	}
	if p.installed != 0 {
		list = append(list, choice{"remove", "卸载手札，恢复原版"})
	}
	return append(list, choice{"browse", "选择其他游戏目录"})
}

func applyTo(g game, p *plan, action, proc string) error {
	busy, err := running(proc)
	if err != nil {
		return err
	}
	if busy {
		return fmt.Errorf("请先在 Steam 中完全退出《空洞骑士》，再运行安装器")
	}
	// A Steam update or a compatibility switch may finish while the dialog
	// is open. Recheck the depot, backup and all three inputs before writing.
	current, err := detect(g.dir)
	if err != nil {
		return err
	}
	if current != g {
		return fmt.Errorf("游戏版本或路径已改变，请重新打开安装器")
	}
	fresh, err := prepareSteam(g.dir, g.exe)
	if err != nil {
		return err
	}
	if fresh.needsBackup != p.needsBackup || fresh.base.digest() != p.base.digest() {
		return fmt.Errorf("原始清单已改变，请重新打开安装器")
	}
	for i, c := range p.changes {
		if !bytes.Equal(c.before, fresh.changes[i].before) {
			return fmt.Errorf("游戏文件已改变，请重新打开安装器")
		}
	}
	want, from := 3, ""
	switch action {
	case "install":
		err = fresh.apply(false)
	case "rollback":
		from = "1.4.0"
		err = fresh.rollback()
	case "remove":
		want = 0
		err = fresh.apply(true)
	default:
		return fmt.Errorf("未识别的操作")
	}
	if err != nil {
		return err
	}
	after, err := prepareSteam(g.dir, g.exe)
	if err != nil {
		return err
	}
	if after.installed != want || after.upgradeFrom != from || after.base.digest() != p.base.digest() ||
		(after.needsBackup && want > 0) {
		return fmt.Errorf("写入后检查未通过，请保留原始备份并重新打开安装器")
	}
	return nil
}

func manageGame(d ui, home, dir, proc string) error {
	for {
		if dir == "" {
			selected, err := d.folder(home)
			if err != nil {
				return err
			}
			if selected == "" {
				return cancelled
			}
			dir = selected
		}
		g, err := detect(dir)
		var p *plan
		if err == nil {
			p, err = prepareSteam(g.dir, g.exe)
		}
		if err != nil {
			action, e := d.menu("无法使用此目录\n"+dir+"\n\n"+err.Error(), []choice{{"browse", "选择其他游戏目录"}, {"done", "退出"}})
			if e != nil {
				return e
			}
			if action != "browse" {
				return nil
			}
			dir = ""
			continue
		}
		text := g.kind() + "   ·   " + state(p) + "\n" + g.dir
		list := options(p)
		action, e := d.menu(text, list)
		if e != nil {
			return e
		}
		if action == "browse" {
			dir = ""
			continue
		}
		if action == "done" {
			return nil
		}
		var prompt, result string
		switch action {
		case "install":
			prompt = list[0].label + "？\n备份游戏清单并登记 Lantern.dll。"
			result = "已安装 " + deckVersion + "。返回游戏模式，从 Steam 启动。\n\n读档后短按左摇杆打开手札，按 B 返回。\n按下右摇杆，再按方向键右可调整旅途设置。"
		case "remove":
			prompt = "卸载手札并恢复本机原版清单？\n游戏存档、现有偏好和备份会保留。"
			result = "已卸载手札，原版清单校验通过。"
		case "rollback":
			prompt = "切回 1.4.0？\n保留长椅和偏好，移除商店合并和四项骨钉辅助。"
			result = "已切回 1.4.0。再次运行 Lantern 即可升级。"
		default:
			return cancelled
		}
		if err := d.confirm(prompt + "\n\n" + g.dir); err != nil {
			return err
		}
		if err := applyTo(g, p, action, proc); err != nil {
			return err
		}
		return d.message(result, false)
	}
}

func chooseGame(d ui, dirs []string) (string, error) {
	if len(dirs) == 0 {
		return "", nil
	}
	if len(dirs) == 1 {
		return dirs[0], nil
	}
	var list []choice
	for i, path := range dirs {
		list = append(list, choice{strconv.Itoa(i + 1), path})
	}
	list = append(list, choice{"browse", "手动选择游戏目录"})
	key, err := d.menu("找到多份《空洞骑士》，请选择 Steam 正在使用的目录", list)
	if err != nil || key == "browse" {
		return "", err
	}
	index, e := strconv.Atoi(key)
	if e != nil || index < 1 || index > len(dirs) {
		return "", cancelled
	}
	return dirs[index-1], nil
}

func run() error {
	console := flag.Bool("terminal", false, "在终端中操作")
	status := flag.Bool("status", false, "只读检查游戏安装状态")
	path := flag.String("game", "", "手动选择游戏根目录")
	flag.Parse()
	if flag.NArg() != 0 {
		return fmt.Errorf("用法：Lantern [--terminal | --status] [--game 游戏目录]")
	}
	home, err := os.UserHomeDir()
	if err != nil || !filepath.IsAbs(home) {
		return fmt.Errorf("无法确定用户目录")
	}
	var dirs []string
	if *path != "" {
		dir, e := filepath.Abs(*path)
		if e != nil {
			return e
		}
		dirs = []string{dir}
	} else {
		dirs = findGames(libraries(home, os.Getenv("XDG_DATA_HOME"), "/run/media"))
	}
	if *status {
		if len(dirs) == 0 {
			return fmt.Errorf("未自动找到游戏，可用 --game 指定游戏目录")
		}
		for _, dir := range dirs {
			g, e := detect(dir)
			if e != nil {
				return e
			}
			p, e := prepareSteam(g.dir, g.exe)
			if e != nil {
				return e
			}
			fmt.Printf("%s   ·   %s\n%s\n", g.kind(), state(p), g.dir)
		}
		return nil
	}
	d, err := chooseUI(*console, *path)
	if err != nil || d == nil {
		return err
	}
	dir, err := chooseGame(d, dirs)
	if err == nil {
		err = manageGame(d, home, dir, "/proc")
	}
	if errors.Is(err, cancelled) {
		return nil
	}
	if err != nil {
		_ = d.message("操作未完成\n\n"+err.Error(), true)
	}
	return err
}

func main() {
	if err := run(); err != nil {
		fmt.Fprintln(os.Stderr, err)
		os.Exit(1)
	}
}
