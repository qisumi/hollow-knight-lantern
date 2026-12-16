package main

import (
	"fmt"
	"path/filepath"
	"runtime"
	"strings"
	"syscall"
	"unsafe"
)

var dialog = syscall.NewLazyDLL("user32.dll").NewProc("MessageBoxW")
var open = syscall.NewLazyDLL("comdlg32.dll").NewProc("GetOpenFileNameW")

func wide(s string) *uint16 { v, _ := syscall.UTF16PtrFromString(s); return v }
func msg(s string, flags uintptr) uintptr {
	title := wide("寻路手札  1.4.1-preview.2   |   Steam · Windows")
	body := wide(s)
	result, _, _ := dialog.Call(0, uintptr(unsafe.Pointer(body)), uintptr(unsafe.Pointer(title)), flags|0x10000)
	runtime.KeepAlive(title)
	runtime.KeepAlive(body)
	return result
}

type openFile struct {
	Size                           uint32
	Owner, Instance                uintptr
	Filter, Custom                 *uint16
	MaxCustom, Index               uint32
	File                           *uint16
	MaxFile                        uint32
	Name                           *uint16
	MaxName                        uint32
	Dir, Title                     *uint16
	Flags                          uint32
	Offset, Extension              uint16
	DefaultExt                     *uint16
	User, Hook, Template, Reserved uintptr
	Reserved2, FlagsEx             uint32
}

func browse(dir string) (string, error) {
	file := make([]uint16, 32768)
	filter := syscall.StringToUTF16("空洞骑士 (hollow_knight.exe)")
	filter = append(filter, syscall.StringToUTF16("hollow_knight.exe")...)
	filter = append(filter, 0)
	of := openFile{Filter: &filter[0], Index: 1, File: &file[0], MaxFile: uint32(len(file)), Title: wide("请选择 Steam 游戏目录中的 hollow_knight.exe"), Flags: 0x80000 | 0x1000 | 0x800 | 8 | 4}
	if dir != "" {
		of.Dir = wide(dir)
	}
	of.Size = uint32(unsafe.Sizeof(of))
	ok, _, _ := open.Call(uintptr(unsafe.Pointer(&of)))
	runtime.KeepAlive(&of)
	if ok == 0 {
		return "", nil
	}
	name := syscall.UTF16ToString(file)
	if !strings.EqualFold(filepath.Base(name), "hollow_knight.exe") {
		return "", fmt.Errorf("请选择 hollow_knight.exe。")
	}
	return filepath.Dir(name), nil
}
func closed() error {
	h, e := syscall.CreateToolhelp32Snapshot(syscall.TH32CS_SNAPPROCESS, 0)
	if e != nil {
		return e
	}
	defer syscall.CloseHandle(h)
	var entry syscall.ProcessEntry32
	entry.Size = uint32(unsafe.Sizeof(entry))
	for e = syscall.Process32First(h, &entry); e == nil; e = syscall.Process32Next(h, &entry) {
		if strings.EqualFold(syscall.UTF16ToString(entry.ExeFile[:]), "hollow_knight.exe") {
			return fmt.Errorf("请完全退出《空洞骑士》，然后重新打开安装器。")
		}
	}
	if e != syscall.ERROR_NO_MORE_FILES {
		return e
	}
	return nil
}
func run() error {
	roots := discoverGames()
	root := ""
	if len(roots) == 1 {
		switch msg("找到 Steam 版《空洞骑士》\n\n"+roots[0]+"\n\n使用此目录吗？\n选择“否”可手动选择 hollow_knight.exe。", 0x23) {
		case 6:
			root = roots[0]
		case 7:
		default:
			return nil
		}
	}
	if root == "" {
		dir := ""
		if len(roots) > 0 {
			dir = roots[0]
		}
		chosen, e := browse(dir)
		if e != nil || chosen == "" {
			return e
		}
		root = chosen
	}
	p, e := prepare(root)
	if e != nil {
		return e
	}
	remove, rollback := false, false
	switch p.installed {
	case 0:
		if msg("安装《寻路手札》1.4.1-preview.2？\n\n"+root+"\n\n将备份两份原版加载清单、写入 Lantern.dll 并登记加载入口。安装器不访问存档。", 0x24) != 6 {
			return nil
		}
	case 3:
		if p.upgradeFrom != "" {
			if msg("发现《寻路手札》"+p.upgradeFrom+"，升级到 1.4.1-preview.2？\n\n"+root+"\n\n同一家商店的目标合并显示。自动锁定、骨钉延伸、攻击间隔缩短和辅助下劈默认开启，保留已有设置。", 0x24) != 6 {
				return nil
			}
			break
		}
		if previous() != nil {
			switch msg("《寻路手札》1.4.1-preview.2 已安装。\n\n"+root+"\n\n是　卸载并恢复原版\n否　查看回退至 1.4.0 的选项\n取消　保持现状", 0x223) {
			case 6:
				remove = true
			case 7:
				if msg("确认回退至《寻路手札》1.4.0？\n\n切回正式版，保留长椅记录与旅途设置。再次运行本安装器可重新升级。", 0x124) != 6 {
					return nil
				}
				rollback = true
			default:
				return nil
			}
		} else {
			if msg("《寻路手札》1.4.1-preview.2 已安装。\n\n"+root+"\n\n是否卸载手札并恢复原版清单？\n选择“否”保留当前安装。", 0x124) != 6 {
				return nil
			}
			remove = true
		}
	default:
		switch msg("发现手札安装不完整。\n\n"+root+"\n\n是：修复安装\n否：卸载并恢复原版\n取消：保持现状", 0x233) {
		case 6:
		case 7:
			remove = true
		default:
			return nil
		}
	}
	if e := closed(); e != nil {
		return e
	}
	if rollback {
		if e := p.rollback(); e != nil {
			return e
		}
		msg("已回退至 1.4.0。再次运行本安装器即可升级。", 0x40)
		return nil
	}
	if e := p.apply(remove); e != nil {
		return e
	}
	if remove {
		msg("已移除手札并恢复加载清单。\n游戏进度和原版清单备份已保留。", 0x40)
	} else {
		msg("安装完成。请从 Steam 启动游戏。\n\n读档后按 G 或短按左摇杆打开手札。按 T 或按下右摇杆，再向右进入旅途设置。按住跳跃可辅助下劈，松手停止。\n也可从“暂停 → 选项 → 寻路手札”进入。\n\n再次运行此工具可管理安装。", 0x40)
	}
	return nil
}
func main() {
	runtime.LockOSThread()
	if e := run(); e != nil {
		msg("操作未完成。\n\n"+e.Error(), 0x10)
	}
}
