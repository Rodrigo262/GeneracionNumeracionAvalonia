.PHONY: restore build format test package package-mac package-win clean all

SOLUTION = $(CURDIR)/GeneracionNumeracionAvalonia.sln
DOTNET ?= dotnet
export DOTNET

restore:
	$(DOTNET) restore $(SOLUTION)

build:
	$(DOTNET) build $(SOLUTION)

format:
	$(DOTNET) format $(SOLUTION)

test:
	$(DOTNET) format $(SOLUTION) --verify-no-changes
	$(DOTNET) test $(SOLUTION)

# El instalador de Windows (Inno Setup) solo se genera en Windows / GitHub Actions;
# aquí se publica el .exe portable.
package: package-mac package-win

package-mac:
	bash package/MacOs/packaging.sh

package-win:
	bash package/Win/publish.sh

clean:
	rm -rf artifacts installer/output
	$(DOTNET) clean $(SOLUTION)

all: restore build test package
