package main

import (
	"os"
	"path/filepath"
	"regexp"
	"strings"
)

// Windows adds its registry locations. Other platforms can test VDF discovery directly.
var registrySteamRoots = func() []string { return nil }

var steamVDFPair = regexp.MustCompile(`(?im)^[ \t]*"(path|[0-9]+|installdir)"[ \t]+"([^"\r\n]+)"`)

func steamValues(file string, installDir bool) []string {
	info, err := os.Stat(file)
	if err != nil || !info.Mode().IsRegular() || info.Size() > 4<<20 {
		return nil
	}
	data, err := os.ReadFile(file)
	if err != nil {
		return nil
	}
	var values []string
	for _, pair := range steamVDFPair.FindAllStringSubmatch(strings.TrimPrefix(string(data), "\ufeff"), -1) {
		if strings.EqualFold(pair[1], "installdir") != installDir {
			continue
		}
		value := strings.ReplaceAll(pair[2], `\\`, `\`)
		// Numbered entries in "apps" are byte counts, not library paths.
		if installDir {
			if value == "." || value == ".." || strings.ContainsAny(value, `/\:`) {
				continue
			}
		} else if !filepath.IsAbs(value) {
			continue
		}
		values = append(values, value)
	}
	return values
}

func discoverGames() []string {
	cwd, _ := os.Getwd()
	exe, _ := os.Executable()
	nearby := []string{cwd}
	if exe != "" {
		nearby = append(nearby, filepath.Dir(exe))
	}
	roots := registrySteamRoots()
	for _, key := range []string{"ProgramFiles(x86)", "ProgramFiles", "ProgramW6432"} {
		if dir := os.Getenv(key); dir != "" {
			roots = append(roots, filepath.Join(dir, "Steam"))
		}
	}
	return steamGames(nearby, roots)
}

func steamGames(nearby, roots []string) []string {
	var result []string
	seen := map[string]bool{}
	const manifest = "appmanifest_367520.acf"
	add := func(dir string) {
		if !filepath.IsAbs(dir) {
			return
		}
		dir = filepath.Clean(dir)
		key := strings.ToLower(dir)
		if seen[key] {
			return
		}
		seen[key] = true
		common := filepath.Dir(dir)
		apps := filepath.Dir(common)
		if !strings.EqualFold(filepath.Base(common), "common") || !strings.EqualFold(filepath.Base(apps), "steamapps") {
			return
		}
		for _, path := range []string{filepath.Join(dir, "hollow_knight.exe"), filepath.Join(apps, manifest)} {
			if info, err := os.Stat(path); err != nil || !info.Mode().IsRegular() {
				return
			}
		}
		if info, err := os.Stat(filepath.Join(dir, "hollow_knight_Data")); err == nil && info.IsDir() {
			result = append(result, dir)
		}
	}
	for _, dir := range nearby {
		add(dir)
	}
	libraries := append([]string(nil), roots...)
	for _, root := range roots {
		if !filepath.IsAbs(root) {
			continue
		}
		for _, sub := range []string{"steamapps", "config"} {
			libraries = append(libraries, steamValues(filepath.Join(root, sub, "libraryfolders.vdf"), false)...)
		}
	}
	for _, root := range libraries {
		if !filepath.IsAbs(root) {
			continue
		}
		apps := filepath.Join(root, "steamapps")
		names := steamValues(filepath.Join(apps, manifest), true)
		if len(names) == 0 {
			names = []string{"Hollow Knight"}
		}
		add(filepath.Join(apps, "common", names[0]))
	}
	return result
}
