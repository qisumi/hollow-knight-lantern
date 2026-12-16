package main

import (
	"bytes"
	"os"
	"path/filepath"
	"testing"
)

func writeFile(t *testing.T, name string, data []byte) {
	t.Helper()
	if err := os.MkdirAll(filepath.Dir(name), 0755); err != nil {
		t.Fatal(err)
	}
	if err := os.WriteFile(name, data, 0644); err != nil {
		t.Fatal(err)
	}
}

func fixture(t *testing.T) (string, string) {
	t.Helper()
	apps := filepath.Join(t.TempDir(), "steamapps")
	root := filepath.Join(apps, "common", "Hollow Knight")
	folder := filepath.Join(root, "hollow_knight_Data")
	writeFile(t, filepath.Join(apps, "appmanifest_367520.acf"), []byte(`"appid" "367520"`))
	writeFile(t, filepath.Join(root, "hollow_knight.exe"), []byte("fixture"))
	writeFile(t, filepath.Join(folder, "app.info"), []byte("Team Cherry\r\nHollow Knight\r\n"))
	writeFile(t, filepath.Join(folder, "StreamingAssets", "BuildMetadata.json"), []byte(`{"revision":12620}`))
	for _, m := range gameModules {
		writeFile(t, filepath.Join(folder, "Managed", m+".dll"), []byte("module"))
	}
	writeFile(t, filepath.Join(folder, "ScriptingAssemblies.json"), []byte(`{"names":["Assembly-CSharp.dll"],"types":[16],"unknown":1}`))
	writeFile(t, filepath.Join(folder, "RuntimeInitializeOnLoads.json"), []byte(`{"root":[{"assemblyName":"Game"}]}`))
	return root, folder
}

func TestLifecycle(t *testing.T) {
	root, folder := fixture(t)
	current := func(want int) *plan {
		t.Helper()
		p, e := prepare(root)
		if e != nil {
			t.Fatal(e)
		}
		if p.installed != want {
			t.Fatalf("installed %d want %d", p.installed, want)
		}
		return p
	}
	p := current(0)
	if err := p.apply(false); err != nil {
		t.Fatal(err)
	}
	installed := current(3)
	if !bytes.Contains(installed.changes[1].before, []byte("unknown")) {
		t.Fatal("unrelated manifest fields lost")
	}
	if previous() == nil {
		t.Fatal("release build needs verified rollback binary")
	}
	if err := installed.rollback(); err != nil {
		t.Fatal(err)
	}
	old := current(3)
	if old.upgradeFrom != "1.3.2" || !bytes.Equal(old.changes[0].before, previous()) {
		t.Fatal("did not detect published 1.3.2")
	}
	if err := old.apply(false); err != nil {
		t.Fatal(err)
	}
	upgraded := current(3)
	if upgraded.upgradeFrom != "" || !bytes.Equal(upgraded.changes[0].before, payload) {
		t.Fatal("upgrade")
	}
	if err := upgraded.apply(true); err != nil {
		t.Fatal(err)
	}
	restored := current(0)
	if restored.needsBackup || p.base.digest() != restored.base.digest() {
		t.Fatal("backup changed")
	}
	for _, c := range p.changes[1:] {
		b, e := os.ReadFile(c.path)
		if e != nil || !bytes.Equal(b, c.before) {
			t.Error("restore", c.path)
		}
	}
	if _, e := os.Lstat(filepath.Join(folder, "Managed", "Lantern.dll")); !os.IsNotExist(e) {
		t.Error("DLL left behind")
	}
}

func TestChangesWhileOpen(t *testing.T) {
	root, _ := fixture(t)
	p, err := prepare(root)
	if err != nil {
		t.Fatal(err)
	}
	writeFile(t, p.changes[2].path, []byte("external"))
	if p.apply(false) == nil {
		t.Fatal("concurrent edit accepted")
	}
	if b, _ := optional(p.changes[0].path); b != nil {
		t.Fatal("DLL not rolled back")
	}
	if b, _ := optional(p.changes[1].path); !bytes.Equal(b, p.base.Scripts) {
		t.Fatal("scripts not rolled back")
	}
	if b, _ := optional(p.changes[2].path); string(b) != "external" {
		t.Fatal("external edit overwritten")
	}
}

func TestCompatibilityChecks(t *testing.T) {
	for _, file := range []string{"StreamingAssets/BuildMetadata.json", "Managed/Lantern.dll", "Managed/Modding.dll", "ScriptingAssemblies.json"} {
		root, data := fixture(t)
		writeFile(t, filepath.Join(data, file), []byte(`{"revision":11833}`))
		if _, err := prepare(root); err == nil {
			t.Error("unexpected acceptance", file)
		}
	}
}
