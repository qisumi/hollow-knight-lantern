package main

import (
	"bytes"
	"encoding/json"
	"fmt"
	"io"
	"os"
	"path/filepath"
	"regexp"
	"strings"
)

var gameModules = []string{
	"Assembly-CSharp", "Unity.InputSystem", "PlayMaker", "UnityEngine.UI",
	"UnityEngine.CoreModule", "UnityEngine.TextRenderingModule", "UnityEngine.IMGUIModule",
	"UnityEngine.UIModule", "UnityEngine.Physics2DModule", "UnityEngine.ImageConversionModule",
}

// Limit reads even when the directory was selected manually.
func gameRead(path string, limit int64) ([]byte, error) {
	st, err := os.Lstat(path)
	if err != nil {
		return nil, err
	}
	if !st.Mode().IsRegular() || st.Size() == 0 || st.Size() > limit {
		return nil, fmt.Errorf("文件大小或类型异常")
	}
	f, err := os.Open(path)
	if err != nil {
		return nil, err
	}
	defer f.Close()
	b, err := io.ReadAll(io.LimitReader(f, limit+1))
	if err == nil && int64(len(b)) != st.Size() {
		return nil, fmt.Errorf("读取时文件发生变化")
	}
	return b, err
}

func gameVersion(data string) error {
	// Prefer the game's own revision. Older releases may not provide this file.
	meta, err := gameRead(filepath.Join(data, "StreamingAssets", "BuildMetadata.json"), 1<<20)
	if err == nil {
		var info struct {
			Revision json.RawMessage `json:"revision"`
		}
		if json.Unmarshal(bytes.TrimPrefix(meta, []byte{0xef, 0xbb, 0xbf}), &info) != nil {
			return fmt.Errorf("BuildMetadata.json 无法解析，请检查游戏文件")
		}
		if len(info.Revision) > 0 {
			if string(info.Revision) != "12620" && string(info.Revision) != `"12620"` {
				return fmt.Errorf("游戏修订号不匹配，仅支持 1.5.12620。请核对 Steam 分支")
			}
			return nil
		}
	} else if !os.IsNotExist(err) {
		return fmt.Errorf("无法读取 BuildMetadata.json，请检查游戏文件")
	}
	// Unity prefixes a serialized UTF-8 string with its byte count.
	b, err := gameRead(filepath.Join(data, "globalgamemanagers"), 64<<20)
	if err != nil || !bytes.Contains(b, []byte("\x09\x00\x00\x001.5.12620\x00")) {
		return fmt.Errorf("需要 Steam 正式版 1.5.12620，请检查游戏版本和分支")
	}
	return nil
}

const (
	windowsGame = "hollow_knight.exe"
	linuxGame   = "hollow_knight.x86_64"
)

func checkGame(root, executable string) error {
	if executable != windowsGame && executable != linuxGame {
		return fmt.Errorf("无法识别游戏启动文件")
	}
	root = filepath.Clean(root)
	data := filepath.Join(root, "hollow_knight_Data")
	managed := filepath.Join(data, "Managed")
	st, err := os.Lstat(filepath.Join(root, executable))
	if err != nil || !st.Mode().IsRegular() || st.Size() == 0 {
		return fmt.Errorf("请选中包含 %s 的游戏根目录", executable)
	}
	info, err := gameRead(filepath.Join(data, "app.info"), 4096)
	lines := strings.Split(strings.TrimSpace(strings.TrimPrefix(string(info), "\ufeff")), "\n")
	if err != nil || len(lines) < 2 || !strings.EqualFold(strings.TrimSpace(lines[0]), "Team Cherry") || !strings.EqualFold(strings.TrimSpace(lines[1]), "Hollow Knight") {
		return fmt.Errorf("app.info 未识别为空洞骑士，请检查安装路径")
	}
	acf, err := gameRead(filepath.Join(filepath.Dir(filepath.Dir(root)), "appmanifest_367520.acf"), 4<<20)
	if err != nil {
		return fmt.Errorf("找不到 Steam 安装清单，请选中 steamapps/common 下的游戏目录")
	}
	// The product version, not the Steam packaging revision, determines compatibility.
	if !regexp.MustCompile(`(?i)"appid"\s+"367520"`).Match(acf) {
		return fmt.Errorf("Steam 游戏编号不匹配，请选择空洞骑士的安装位置")
	}
	if err := gameVersion(data); err != nil {
		return err
	}
	for _, path := range []string{"BepInEx", "doorstop_config.ini", ".doorstop_version", "MelonLoader", "hollow_knight_Data/Managed/Modding.dll", "hollow_knight_Data/Managed/ModdingAPI.dll", "hollow_knight_Data/Managed/MonoMod.RuntimeDetour.dll"} {
		if _, err := os.Lstat(filepath.Join(root, path)); !os.IsNotExist(err) {
			return fmt.Errorf("检测到其他加载器或无法检查 %s，请先恢复原版游戏", path)
		}
	}
	for _, module := range gameModules {
		name := module + ".dll"
		st, err := os.Lstat(filepath.Join(managed, name))
		if err != nil || !st.Mode().IsRegular() || st.Size() == 0 {
			return fmt.Errorf("缺少有效的 %s，请检查 Steam 游戏文件", name)
		}
	}
	// The HK Modding API adds managed types to the game assembly. No DLL is loaded.
	code, err := gameRead(filepath.Join(managed, "Assembly-CSharp.dll"), 128<<20)
	if err != nil {
		return fmt.Errorf("无法检查游戏主程序集，请恢复原版游戏")
	}
	if bytes.Contains(code, []byte("Modding.ModHooks")) || bytes.Contains(code, []byte("ModHooks\x00")) && bytes.Contains(code, []byte("Modding\x00")) {
		return fmt.Errorf("游戏主程序集含 Modding API，请先用原管理器恢复原版")
	}
	return nil
}
