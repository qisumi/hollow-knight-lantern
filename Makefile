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
