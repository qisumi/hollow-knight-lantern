DOTNET := ./tools/dotnet.sh
PYTHON := /usr/bin/python3 -IB

.PHONY: build sdk test verify package

build:
	$(DOTNET) build Lantern.csproj -c Release --nologo -p:UseSharedCompilation=false

sdk:
	./tools/sdk.sh

test:
	$(PYTHON) -m unittest discover -s tests -v
	$(DOTNET) run --project tests/routing -c Release -p:UseSharedCompilation=false

verify: build test
	$(PYTHON) tools/package.py --verify

package: verify
	$(PYTHON) tools/package.py

.PHONY: windows
windows: build
	cp artifacts/Release/Lantern.dll windows/Lantern.dll
	cp .local/组件/Lantern-1.4.0.dll windows/Lantern-1.4.0.dll
	cd windows && go test ./...
	cd windows && GOOS=windows GOARCH=amd64 CGO_ENABLED=0 go build -trimpath -buildvcs=false -ldflags="-H windowsgui" -o ../artifacts/Lantern.exe .
	$(PYTHON) tools/package_windows.py

.PHONY: steamdeck
steamdeck: build
	$(PYTHON) tools/package_deck.py

.PHONY: dist
dist: package windows steamdeck
	$(PYTHON) tools/dist.py
