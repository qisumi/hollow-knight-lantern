package main

import (
	"syscall"
	"unsafe"
)

func init() {
	registrySteamRoots = func() []string {
		var roots []string
		for _, item := range []struct {
			hive      syscall.Handle
			key, name string
		}{
			{syscall.HKEY_CURRENT_USER, `Software\Valve\Steam`, "SteamPath"},
			{syscall.HKEY_LOCAL_MACHINE, `Software\WOW6432Node\Valve\Steam`, "InstallPath"},
			{syscall.HKEY_LOCAL_MACHINE, `Software\Valve\Steam`, "InstallPath"},
		} {
			k, _ := syscall.UTF16PtrFromString(item.key)
			name, _ := syscall.UTF16PtrFromString(item.name)
			var h syscall.Handle
			if syscall.RegOpenKeyEx(item.hive, k, 0, syscall.KEY_QUERY_VALUE, &h) != nil {
				continue
			}
			buf := make([]uint16, 32768)
			n := uint32(len(buf) * 2)
			var typ uint32
			err := syscall.RegQueryValueEx(h, name, nil, &typ, (*byte)(unsafe.Pointer(&buf[0])), &n)
			syscall.RegCloseKey(h)
			if err == nil && typ == syscall.REG_SZ && n >= 2 {
				roots = append(roots, syscall.UTF16ToString(buf[:n/2]))
			}
		}
		return roots
	}
}
