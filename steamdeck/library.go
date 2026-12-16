package main

import (
	"bytes"
	"fmt"
	"os"
	"path/filepath"
	"regexp"
	"strings"
)

const deckManifest = "appmanifest_367520.acf"

type game struct {
	dir string
	exe string
}

func (g game) kind() string {
	if g.exe == linuxGame {
		return "Linux 原生版"
	}
	return "Windows 版 · Proton"
}

// Steam writes both the internal library and removable volumes into the VDF.
// The bounded mount scan also works when Steam has not refreshed that file.
func libraries(home, xdg, media string) []string {
	roots := []string{
		filepath.Join(home, ".local/share/Steam"), filepath.Join(home, ".steam/steam"),
		filepath.Join(home, ".steam/root"), filepath.Join(home, ".steam/debian-installation"),
		filepath.Join(home, ".var/app/com.valvesoftware.Steam/.local/share/Steam"),
	}
	if filepath.IsAbs(xdg) {
		roots = append(roots, filepath.Join(xdg, "Steam"))
	}
	for _, root := range roots {
		for _, sub := range []string{"steamapps", "config"} {
			roots = append(roots, steamValues(filepath.Join(root, sub, "libraryfolders.vdf"), false)...)
		}
	}
	if filepath.IsAbs(media) {
		for _, base := range []string{media, filepath.Join(media, filepath.Base(home))} {
			entries, _ := os.ReadDir(base)
			for _, entry := range entries {
				if !entry.IsDir() && entry.Type()&os.ModeSymlink == 0 {
					continue
				}
				dir := filepath.Join(base, entry.Name())
				roots = append(roots, dir, filepath.Join(dir, "SteamLibrary"))
			}
		}
	}
	return roots
}

func gameFolder(path string) (string, error) {
	// Resolve aliases of a Steam library, never a substitute for the game's
	// own directory. A file selected from the Steam file browser also works.
	if !filepath.IsAbs(path) {
		return "", fmt.Errorf("请选择完整的游戏目录")
	}
	path = filepath.Clean(path)
	switch filepath.Base(path) {
	case windowsGame, linuxGame, "hollow_knight_Data":
		path = filepath.Dir(path)
	}
	dir, err := filepath.EvalSymlinks(path)
	if err != nil {
		return "", fmt.Errorf("找不到游戏目录，请确认存储卡已挂载")
	}
	common := filepath.Dir(dir)
	apps := filepath.Dir(common)
	if filepath.Base(common) != "common" || filepath.Base(apps) != "steamapps" {
		return "", fmt.Errorf("请选择 steamapps/common 下的 Hollow Knight 文件夹")
	}
	acf := filepath.Join(apps, deckManifest)
	if _, err := gameRead(acf, 4<<20); err != nil {
		return "", fmt.Errorf("未找到 Steam 游戏清单 %s", deckManifest)
	}
	if names := steamValues(acf, true); len(names) > 0 && names[0] != filepath.Base(dir) {
		return "", fmt.Errorf("文件夹名称与 Steam 安装清单不符，请从 Steam 浏览本地文件")
	}
	return dir, nil
}

func findGames(roots []string) []string {
	var result []string
	seen := map[string]bool{}
	for _, root := range roots {
		if !filepath.IsAbs(root) {
			continue
		}
		apps := filepath.Join(root, "steamapps")
		names := steamValues(filepath.Join(apps, deckManifest), true)
		if len(names) == 0 {
			names = []string{"Hollow Knight"}
		}
		path := filepath.Join(apps, "common", names[0])
		if _, err := os.Stat(filepath.Join(path, "hollow_knight_Data")); err != nil {
			continue
		}
		dir, err := gameFolder(path)
		if err == nil && !seen[dir] {
			seen[dir] = true
			result = append(result, dir)
		}
	}
	return result
}

func detect(path string) (game, error) {
	root, err := gameFolder(path)
	if err != nil {
		return game{}, err
	}
	g := game{dir: root}
	for _, exe := range []string{linuxGame, windowsGame} {
		st, err := os.Lstat(filepath.Join(root, exe))
		if os.IsNotExist(err) {
			continue
		}
		if err != nil || !st.Mode().IsRegular() || st.Size() == 0 {
			return game{}, fmt.Errorf("无法识别启动文件 %s，请验证游戏完整性", exe)
		}
		if g.exe != "" {
			return game{}, fmt.Errorf("同时找到 Linux 和 Windows 启动文件，无法判断正在使用的清单。请在 Steam 中确认游戏版本并验证完整性")
		}
		g.exe = exe
	}
	if g.exe == "" {
		return game{}, fmt.Errorf("未找到 %s 或 %s，请选游戏根目录", linuxGame, windowsGame)
	}
	for _, extra := range []string{"libdoorstop.so", "libdoorstop_x64.so", "run_bepinex.sh", "doorstop_libs"} {
		if _, err := os.Lstat(filepath.Join(root, extra)); !os.IsNotExist(err) {
			return game{}, fmt.Errorf("检测到其他加载器或无法检查 %s，请先用原管理器恢复游戏", extra)
		}
	}
	return g, nil
}

// Linux truncates process names to 15 bytes. Wine may present either a
// Windows path or a Linux path. Check the executable name, never arbitrary
// arguments (the installer and a file manager may also mention the game).
var pidName = regexp.MustCompile("^[0-9]+$")

func wineTarget(argv []byte) bool {
	// Some Proton builds retain the preloader and Wine executable before
	// the Windows program in /proc/PID/cmdline. Ignore any later arguments.
	for i := 0; i < 3 && len(argv) != 0; i++ {
		arg, rest, _ := bytes.Cut(argv, []byte{0})
		name := filepath.Base(strings.ReplaceAll(string(arg), "\\", "/"))
		switch strings.ToLower(name) {
		case "wine", "wine64", "wine-preloader", "wine64-preloader":
			argv = rest
		default:
			return strings.EqualFold(name, windowsGame)
		}
	}
	return false
}

func running(proc string) (bool, error) {
	entries, err := os.ReadDir(proc)
	if err != nil {
		return false, fmt.Errorf("无法检查游戏进程，请在 SteamOS 桌面模式下运行")
	}
	for _, entry := range entries {
		if !entry.IsDir() || !pidName.MatchString(entry.Name()) {
			continue
		}
		dir := filepath.Join(proc, entry.Name())
		comm, _ := os.ReadFile(filepath.Join(dir, "comm"))
		name := strings.TrimSpace(string(comm))
		if name == "" {
			continue
		}
		if strings.EqualFold(name, linuxGame[:15]) || strings.EqualFold(name, windowsGame[:15]) ||
			strings.EqualFold(name, linuxGame) || strings.EqualFold(name, windowsGame) {
			return true, nil
		}
		exe, _ := os.Readlink(filepath.Join(dir, "exe"))
		binary := filepath.Base(strings.TrimSuffix(exe, " (deleted)"))
		if binary == linuxGame || strings.EqualFold(binary, windowsGame) {
			return true, nil
		}
		if !strings.HasPrefix(strings.ToLower(name), "wine") && !strings.HasPrefix(binary, "wine") {
			continue
		}
		argv, _ := os.ReadFile(filepath.Join(dir, "cmdline"))
		if wineTarget(argv) {
			return true, nil
		}
	}
	return false, nil
}
