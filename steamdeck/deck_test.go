package main

import (
	"bufio"
	"bytes"
	"errors"
	"io"
	"os"
	"path/filepath"
	"strings"
	"testing"
)

func deckGame(t *testing.T, exe string) (game, string) {
	t.Helper()
	root, data := fixture(t)
	if exe == linuxGame {
		if err := os.Rename(filepath.Join(root, windowsGame), filepath.Join(root, exe)); err != nil {
			t.Fatal(err)
		}
	}
	g, err := detect(filepath.Join(root, exe))
	if err != nil || g.exe != exe {
		t.Fatalf("detect %s: %v / %v", exe, g, err)
	}
	return g, data
}

func checked(t *testing.T, g game) *plan {
	t.Helper()
	p, err := prepareSteam(g.dir, g.exe)
	if err != nil {
		t.Fatal(err)
	}
	return p
}

func TestDeckLibraryDiscovery(t *testing.T) {
	base, err := filepath.EvalSymlinks(t.TempDir())
	if err != nil {
		t.Fatal(err)
	}
	home := filepath.Join(base, "deck")
	media := filepath.Join(base, "media")
	steam := filepath.Join(home, ".local/share/Steam")
	external := filepath.Join(base, "Steam Library 游戏")
	roots := []string{steam, external, filepath.Join(media, "deck", "SD Card", "SteamLibrary"),
		filepath.Join(media, "mmcblk0p1"), filepath.Join(home, ".var/app/com.valvesoftware.Steam/.local/share/Steam")}
	seen := make(map[string]bool)
	for _, lib := range roots {
		apps := filepath.Join(lib, "steamapps")
		dir := filepath.Join(apps, "common", "HK custom")
		if err := os.MkdirAll(filepath.Join(dir, "hollow_knight_Data"), 0755); err != nil {
			t.Fatal(err)
		}
		writeFile(t, filepath.Join(apps, deckManifest), []byte("\"appid\" \"367520\"\n\"installdir\" \"HK custom\"\n"))
		seen[dir] = true
	}
	writeFile(t, filepath.Join(steam, "steamapps/libraryfolders.vdf"),
		[]byte("\"path\" \""+external+"\"\n\"367520\" \"8192\"\n"))
	if err := os.MkdirAll(filepath.Join(home, ".steam"), 0755); err != nil {
		t.Fatal(err)
	}
	if err := os.Symlink(steam, filepath.Join(home, ".steam/root")); err != nil {
		t.Fatal(err)
	}
	for _, dir := range findGames(libraries(home, filepath.Join(home, ".local/share"), media)) {
		if !seen[dir] {
			t.Fatalf("duplicate or spurious library %s", dir)
		}
		delete(seen, dir)
	}
	if len(seen) != 0 {
		t.Fatalf("missed games %v", seen)
	}
}

func TestDeckSeparateBackups(t *testing.T) {
	g, data := deckGame(t, linuxGame)
	proc := t.TempDir()
	var backups []string
	for _, exe := range []string{linuxGame, windowsGame} {
		if exe != g.exe {
			if err := os.Rename(filepath.Join(g.dir, g.exe), filepath.Join(g.dir, exe)); err != nil {
				t.Fatal(err)
			}
			g.exe = exe
		}
		writeFile(t, filepath.Join(data, "ScriptingAssemblies.json"),
			[]byte("{\"names\":[\"Assembly-CSharp.dll\"],\"types\":[16],\"os\":\""+exe+"\"}"))
		start := checked(t, g)
		if !start.needsBackup || start.installed != 0 {
			t.Fatal("reusing a backup from the other platform")
		}
		for _, op := range []string{"install", "rollback", "install", "remove"} {
			if err := applyTo(g, checked(t, g), op, proc); err != nil {
				t.Fatal(exe, op, err)
			}
		}
		if p := checked(t, g); p.installed != 0 || p.needsBackup || p.base.digest() != start.base.digest() {
			t.Fatal("original files not restored")
		}
		backups = append(backups, start.backup)
	}
	if backups[0] == backups[1] || filepath.Base(backups[1]) != "Lantern-1.5.12620.backup.json" {
		t.Fatal("lost compatibility with the Windows installer")
	}
	for _, name := range backups {
		if _, err := os.Stat(name); err != nil {
			t.Fatal(err)
		}
	}
}

func TestDeckInvalidLayouts(t *testing.T) {
	for _, extra := range []string{windowsGame, "libdoorstop.so", "doorstop_libs", "run_bepinex.sh"} {
		g, _ := deckGame(t, linuxGame)
		writeFile(t, filepath.Join(g.dir, extra), []byte("conflict"))
		if _, err := detect(g.dir); err == nil {
			t.Fatal("unexpected acceptance", extra)
		}
	}
	g, _ := deckGame(t, linuxGame)
	if _, err := prepare(g.dir); err == nil {
		t.Fatal("Windows installer accepted Linux depot")
	}
	if err := os.Rename(filepath.Join(g.dir, linuxGame), filepath.Join(g.dir, "fake")); err != nil {
		t.Fatal(err)
	}
	if err := os.Symlink("fake", filepath.Join(g.dir, linuxGame)); err != nil {
		t.Fatal(err)
	}
	if _, err := detect(g.dir); err == nil {
		t.Fatal("unexpected executable symlink")
	}
}

func TestDeckRefuseChangesWhileOpen(t *testing.T) {
	g, _ := deckGame(t, linuxGame)
	p := checked(t, g)
	proc := t.TempDir()
	writeFile(t, filepath.Join(proc, "77/comm"), []byte(linuxGame[:15]+"\n"))
	if applyTo(g, p, "install", proc) == nil {
		t.Fatal("running game")
	}
	writeFile(t, filepath.Join(proc, "77/comm"), []byte("dolphin\n"))
	writeFile(t, p.changes[1].path, append(p.base.Scripts, '\n'))
	if applyTo(g, p, "install", proc) == nil {
		t.Fatal("changed manifest")
	}
	if err := os.Rename(filepath.Join(g.dir, g.exe), filepath.Join(g.dir, windowsGame)); err != nil {
		t.Fatal(err)
	}
	if applyTo(g, p, "install", proc) == nil {
		t.Fatal("changed depot")
	}
	for _, file := range []string{p.backup, p.changes[0].path} {
		if _, err := os.Lstat(file); !os.IsNotExist(err) {
			t.Fatal("unexpected write", file)
		}
	}
}

func TestDeckProcesses(t *testing.T) {
	proc := t.TempDir()
	for _, c := range []struct {
		comm, arg string
		busy      bool
	}{
		{linuxGame[:15], "", true},
		{windowsGame[:15], "", true},
		{"wine64-preloade", "Z:\\steamapps\\common\\Hollow Knight\\HOLLOW_KNIGHT.EXE", true},
		{"wine", "/tmp/hollow_knight.exe", true},
		{"wine64-preloade", "/bin/wine64-preloader\000/bin/wine64\000Z:\\Game\\hollow_knight.exe", true},
		{"wine", "wine\000notepad.exe\000hollow_knight.exe", false},
		{"dolphin", "/tmp/hollow_knight.exe", false},
		{"Lantern", "Lantern\000--game\000hollow_knight.x86_64", false},
	} {
		writeFile(t, filepath.Join(proc, "42/comm"), []byte(c.comm+"\n"))
		writeFile(t, filepath.Join(proc, "42/cmdline"), []byte(c.arg+"\000"))
		if got, err := running(proc); err != nil || got != c.busy {
			t.Fatal(c, got, err)
		}
	}
	writeFile(t, filepath.Join(proc, "42/comm"), []byte("UnityMain\n"))
	if err := os.Symlink("/games/"+linuxGame, filepath.Join(proc, "42/exe")); err != nil {
		t.Fatal(err)
	}
	if ok, err := running(proc); err != nil || !ok {
		t.Fatal("missed renamed Unity process", err)
	}
}

func scripted(input string, out io.Writer) terminal {
	return terminal{bufio.NewScanner(strings.NewReader(input)), out}
}

func TestDeckNoWriteWithoutConfirmation(t *testing.T) {
	g, _ := deckGame(t, linuxGame)
	proc := t.TempDir()
	for _, input := range []string{"", "\n", "1\n", "1\nn\n", "1\n \n", "2\n\n"} {
		if err := manageGame(scripted(input, io.Discard), t.TempDir(), g.dir, proc); !errors.Is(err, cancelled) {
			t.Fatal(input, err)
		}
		if p := checked(t, g); p.installed != 0 || !p.needsBackup {
			t.Fatal("wrote before confirmation")
		}
	}
	var out bytes.Buffer
	if err := manageGame(scripted("1\ny\n", &out), t.TempDir(), g.dir, proc); err != nil {
		t.Fatal(err)
	}
	if checked(t, g).installed != 3 || !strings.Contains(out.String(), "已安装 "+deckVersion) {
		t.Fatal(out.String())
	}
}
