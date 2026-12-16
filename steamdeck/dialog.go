package main

import (
	"bufio"
	"errors"
	"fmt"
	"io"
	"os"
	"os/exec"
	"path/filepath"
	"strconv"
	"strings"
)

const title = "寻路手札 " + deckVersion + " · Steam Deck"

var cancelled = errors.New("已取消")

type choice struct{ key, label string }
type ui interface {
	menu(string, []choice) (string, error)
	folder(string) (string, error)
	confirm(string) error
	message(string, bool) error
}

// Always supply paths as arguments, never as shell commands. Only numeric
// indexes or our own short IDs are accepted from the native dialog.
type desktop struct{ kde, gtk string }

func ask(tool string, args []string) (string, error) {
	out, err := exec.Command(tool, args...).Output()
	if err != nil {
		var ex *exec.ExitError
		if errors.As(err, &ex) && (ex.ExitCode() == 1 || ex.ExitCode() == 5) {
			return "", cancelled
		}
		return "", fmt.Errorf("无法显示对话框，请在 Konsole 运行 ./Lantern --terminal。%w", err)
	}
	return strings.TrimSuffix(string(out), "\n"), nil
}

// A broken desktop helper can be replaced. A user's cancellation is final.
// Only re-open the dialog, never repeat an installation or removal.
func (d *desktop) show(kde, gtk []string) (string, error) {
	if d.kde != "" {
		out, err := ask(d.kde, kde)
		if err == nil || errors.Is(err, cancelled) || d.gtk == "" {
			return out, err
		}
		d.kde = ""
	}
	return ask(d.gtk, gtk)
}

func (d *desktop) menu(text string, items []choice) (string, error) {
	kde := []string{"--title", title, "--menu", text}
	gtk := []string{"--list", "--title=" + title, "--width=570", "--height=370", "--no-markup", "--text=" + text,
		"--column=ID", "--column=操作", "--hide-column=1", "--print-column=1"}
	for _, entry := range items {
		kde = append(kde, entry.key, entry.label)
		gtk = append(gtk, entry.key, entry.label)
	}
	id, err := d.show(kde, gtk)
	if err != nil {
		return "", err
	}
	for _, entry := range items {
		if id == entry.key {
			return id, nil
		}
	}
	return "", cancelled
}
func (d *desktop) folder(home string) (string, error) {
	const caption = "选择 steamapps/common 下的 Hollow Knight 文件夹"
	return d.show([]string{"--title", caption, "--getexistingdirectory", home},
		[]string{"--file-selection", "--directory", "--title=" + caption, "--filename=" + home + "/"})
}
func (d *desktop) confirm(text string) error {
	_, err := d.show([]string{"--title", title, "--yesno", text},
		[]string{"--question", "--no-markup", "--width=510", "--title=" + title, "--text=" + text})
	return err
}
func (d *desktop) message(text string, bad bool) error {
	kde, gtk := "--msgbox", "--info"
	if bad {
		kde, gtk = "--error", "--error"
	}
	_, err := d.show([]string{"--title", title, kde, text},
		[]string{gtk, "--no-markup", "--width=510", "--title=" + title, "--text=" + text})
	return err
}

type terminal struct {
	input *bufio.Scanner
	out   io.Writer
}

func (t terminal) line() string {
	if !t.input.Scan() {
		return ""
	}
	return strings.TrimSpace(t.input.Text())
}
func (t terminal) menu(text string, items []choice) (string, error) {
	fmt.Fprintln(t.out, text)
	for i, c := range items {
		fmt.Fprintf(t.out, "  %d  %s\n", i+1, c.label)
	}
	fmt.Fprint(t.out, "输入序号，回车取消 > ")
	i, err := strconv.Atoi(t.line())
	if err != nil || i < 1 || i > len(items) {
		return "", cancelled
	}
	return items[i-1].key, nil
}
func (t terminal) folder(home string) (string, error) {
	fmt.Fprint(t.out, "输入游戏目录的完整路径，回车取消 > ")
	dir := t.line()
	if dir == "" {
		return "", cancelled
	}
	if strings.HasPrefix(dir, "~/") {
		dir = filepath.Join(home, dir[2:])
	}
	return dir, nil
}
func (t terminal) confirm(s string) error {
	fmt.Fprintf(t.out, "%s\n确认操作？[y/N] ", s)
	if !strings.EqualFold(t.line(), "y") {
		return cancelled
	}
	return nil
}
func (t terminal) message(text string, _ bool) error {
	_, err := fmt.Fprintln(t.out, text)
	return err
}

func chooseUI(console bool, gamePath string) (ui, error) {
	if !console && (os.Getenv("DISPLAY") != "" || os.Getenv("WAYLAND_DISPLAY") != "") {
		d := &desktop{}
		if path, err := exec.LookPath("kdialog"); err == nil {
			d.kde = path
		}
		if path, err := exec.LookPath("zenity"); err == nil {
			d.gtk = path
		}
		if d.kde != "" || d.gtk != "" {
			return d, nil
		}
		if path, err := exec.LookPath("konsole"); err == nil {
			self, e := os.Executable()
			if e != nil {
				return nil, e
			}
			args := []string{"--hold", "-e", self, "--terminal"}
			if gamePath != "" {
				dir, err := filepath.Abs(gamePath)
				if err != nil {
					return nil, err
				}
				args = append(args, "--game", dir)
			}
			return nil, exec.Command(path, args...).Run()
		}
	}
	return terminal{bufio.NewScanner(os.Stdin), os.Stdout}, nil
}
