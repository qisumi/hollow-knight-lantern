package main

import (
	"bytes"
	"crypto/sha256"
	"embed"
	"encoding/json"
	"fmt"
	"os"
	"path/filepath"
	"strings"
)

//go:embed Lantern*.dll
var components embed.FS

var payload, payloadError = components.ReadFile("Lantern.dll")

const windowsPreview2 = "590166d234a39dea8a3e25aa6aa41cc41a841e02a6405caba42480e7576f3b13"
const windowsAim1 = "dcce6f0e2b6c2f373c81e34a7399aedacc6b8264b8b4538928471388d8fac4ae"
const windows140 = "5d797474342af923b5d5f7811a08fa5e183c5ad33cdd9ce77210520ada0af5af"
const windows131 = "42d83617ab3b3aa64d2205b536abfb0d25c0acbb7302ef93738e23f163846501"
const windows132 = "1d10a76d5ab7ba3ec5bb5aa16521d3fa95116cbfb3e03a82c6c1b7f46604836e"

func priorVersion(data []byte) string {
	switch fmt.Sprintf("%x", sha256.Sum256(data)) {
	case windowsPreview2:
		return "1.4.1-preview.2"
	case windowsAim1:
		return "1.4.1-aim.1"
	case windows140:
		return "1.4.0"
	case windows131:
		return "1.3.1"
	case windows132:
		return "1.3.2"
	}
	return ""
}

// Only roll back to a verified copy of the published map release.
func previous() []byte {
	data, err := components.ReadFile("Lantern-1.4.0.dll")
	if err != nil || priorVersion(data) != "1.4.0" {
		return nil
	}
	return data
}

type original struct {
	Scripts []byte
	Loads   []byte
}
type archive struct {
	Original original
	Checksum string
}
type change struct {
	path          string
	before, after []byte
}
type plan struct {
	upgradeFrom string
	changes     []change
	installed   int
	backup      string
	base        original
	needsBackup bool
}

func (o original) digest() string {
	b, _ := json.Marshal(o)
	return fmt.Sprintf("%x", sha256.Sum256(b))
}
func patch(src []byte, scripts bool) ([]byte, error) {
	var fields map[string]json.RawMessage
	bad := fmt.Errorf("加载清单不符合预期或已有其他手札条目。请先恢复原版清单。")
	if json.Unmarshal(bytes.TrimPrefix(src, []byte{239, 187, 191}), &fields) != nil {
		return nil, bad
	}
	if scripts {
		var names []string
		var types []int
		if json.Unmarshal(fields["names"], &names) != nil || json.Unmarshal(fields["types"], &types) != nil || len(names) != len(types) {
			return nil, bad
		}
		assemblyType := 0
		for i, n := range names {
			if strings.EqualFold(n, "Lantern.dll") {
				return nil, bad
			}
			if strings.EqualFold(n, "Assembly-CSharp.dll") {
				assemblyType = types[i]
			}
		}
		if assemblyType == 0 {
			return nil, bad
		}
		fields["names"], _ = json.Marshal(append(names, "Lantern.dll"))
		fields["types"], _ = json.Marshal(append(types, assemblyType))
	} else {
		var entries []json.RawMessage
		if json.Unmarshal(fields["root"], &entries) != nil || len(entries) == 0 {
			return nil, bad
		}
		for _, entry := range entries {
			var r struct{ AssemblyName string }
			if json.Unmarshal(entry, &r) != nil || r.AssemblyName == "" || strings.EqualFold(r.AssemblyName, "Lantern") {
				return nil, bad
			}
		}
		entry := json.RawMessage(`{"assemblyName":"Lantern","nameSpace":"Wayfinder","className":"Loader","methodName":"Load","loadTypes":0,"isUnityClass":false}`)
		fields["root"], _ = json.Marshal(append(entries, entry))
	}
	return json.Marshal(fields)
}
func optional(name string) ([]byte, error) {
	b, e := gameRead(name, 4<<20)
	if os.IsNotExist(e) {
		return nil, nil
	}
	return b, e
}
func prepare(root string) (*plan, error) {
	return prepareSteam(root, windowsGame)
}

func backupName(executable string) string {
	// Steam can replace a Linux depot with the Windows depot in the same
	// directory. Never restore one platform's Unity records into the other.
	if executable == linuxGame {
		return "Lantern-1.5.12620-linux.backup.json"
	}
	return "Lantern-1.5.12620.backup.json"
}

func prepareSteam(root, executable string) (*plan, error) {
	if payloadError != nil || len(payload) == 0 || len(payload) > 4<<20 {
		return nil, fmt.Errorf("安装器缺少有效的手札组件。")
	}
	if err := checkGame(root, executable); err != nil {
		return nil, err
	}
	data := filepath.Join(root, "hollow_knight_Data")
	for _, dir := range []string{data, filepath.Join(data, "Managed")} {
		f, err := os.Lstat(dir)
		if err != nil || !f.IsDir() || f.Mode()&os.ModeSymlink != 0 {
			return nil, fmt.Errorf("无法访问游戏目录 %s", dir)
		}
	}
	p := &plan{backup: filepath.Join(root, backupName(executable))}
	files := []string{filepath.Join(data, "ScriptingAssemblies.json"), filepath.Join(data, "RuntimeInitializeOnLoads.json")}
	var now [2][]byte
	for i, path := range files {
		b, e := gameRead(path, 1<<20)
		if e != nil {
			return nil, e
		}
		now[i] = b
	}
	backup, e := optional(p.backup)
	if e != nil {
		return nil, e
	}
	if backup == nil {
		p.base = original{now[0], now[1]}
		p.needsBackup = true
	} else {
		var ar archive
		if json.Unmarshal(backup, &ar) != nil || ar.Checksum != ar.Original.digest() {
			return nil, fmt.Errorf("原版清单备份损坏，已停止。请保留备份。")
		}
		p.base = ar.Original
	}
	dll := filepath.Join(data, "Managed", "Lantern.dll")
	old, e := optional(dll)
	if e != nil {
		return nil, e
	}
	if old != nil {
		if !bytes.Equal(old, payload) {
			p.upgradeFrom = priorVersion(old)
			if p.upgradeFrom == "" {
				return nil, fmt.Errorf("已有其他版本的 Lantern.dll，请先用原安装器卸载。")
			}
		}
		p.installed++
	}
	p.changes = append(p.changes, change{dll, old, payload})
	for i, b := range [][]byte{p.base.Scripts, p.base.Loads} {
		mod, e := patch(b, i == 0)
		if e != nil {
			return nil, e
		}
		if bytes.Equal(now[i], mod) {
			p.installed++
		} else if !bytes.Equal(now[i], b) {
			return nil, fmt.Errorf("%s 与备份不一致。已停止以免覆盖其他改动。", filepath.Base(files[i]))
		}
		p.changes = append(p.changes, change{files[i], now[i], mod})
	}
	return p, nil
}
func replace(c change) error {
	current, e := optional(c.path)
	if e != nil {
		return e
	}
	if !bytes.Equal(current, c.before) {
		return fmt.Errorf("操作期间文件已改变：%s", c.path)
	}
	if c.after == nil {
		return os.Remove(c.path)
	}
	f, e := os.CreateTemp(filepath.Dir(c.path), ".lantern-*.tmp")
	if e != nil {
		return e
	}
	name := f.Name()
	defer os.Remove(name)
	if _, e = f.Write(c.after); e == nil {
		e = f.Sync()
	}
	closeErr := f.Close()
	if e != nil {
		return e
	}
	if closeErr != nil {
		return closeErr
	}
	return os.Rename(name, c.path)
}
func (p *plan) rollback() error {
	prior := previous()
	if p.installed != 3 || p.upgradeFrom != "" || len(prior) == 0 || !bytes.Equal(p.changes[0].before, payload) {
		return fmt.Errorf("未找到完整的 1.4.1 安装或可用的 1.4.0 回退组件。")
	}
	p.changes[0].after = prior
	return p.apply(false)
}
func (p *plan) apply(remove bool) error {
	var queue []change
	if p.needsBackup && !remove {
		a := archive{p.base, p.base.digest()}
		b, _ := json.Marshal(a)
		queue = append(queue, change{p.backup, nil, b})
	}
	if remove {
		queue = append(queue, change{p.changes[2].path, p.changes[2].before, p.base.Loads},
			change{p.changes[1].path, p.changes[1].before, p.base.Scripts},
			change{p.changes[0].path, p.changes[0].before, nil})
	} else {
		queue = append(queue, p.changes...)
	}
	var done []change
	for _, c := range queue {
		if bytes.Equal(c.before, c.after) {
			continue
		}
		if err := replace(c); err != nil {
			for i := len(done) - 1; i >= 0; i-- {
				x := done[i]
				if x.path == p.backup {
					continue
				}
				if undo := replace(change{x.path, x.after, x.before}); undo != nil {
					return fmt.Errorf("操作未完成，自动恢复失败。请保留备份。%v / %v", err, undo)
				}
			}
			return err
		}
		done = append(done, c)
	}
	return nil
}
