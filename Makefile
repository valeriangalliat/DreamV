BOTTLE   ?= Grand Theft Auto V
GAME     ?= $(HOME)/Library/Application Support/CrossOver/Bottles/$(BOTTLE)/drive_c/Program Files/Rockstar Games/Grand Theft Auto V Legacy
ENT_DB   ?= $(HOME)/Library/Application Support/CrossOver/Bottles/$(BOTTLE)/drive_c/users/crossover/AppData/Roaming/GTAV Enhanced Native Trainer/ent.db
GAME_WIN ?= C:\Program Files\Rockstar Games\Grand Theft Auto V Legacy
WINE     ?= /Applications/CrossOver.app/Contents/SharedSupport/CrossOver/bin/wine
SHVDN3   := downloads/ScriptHookVDotNet/ScriptHookVDotNet3.dll
SCRIPT_DLLS := ammunation/AmmuNation.dll persistence3-blips/Persistence3Blips.dll random-plates/RandomPlates.dll
OIV      := "$(WINE)" --bottle "$(BOTTLE)" downloads/OIVPackageInstaller/CodeWalker.OIVInstaller.exe --game "$(GAME_WIN)" --force --skip_backup --install

.PHONY: all
all: downloads/ScriptHookV \
	downloads/ScriptHookVDotNet \
	$(SCRIPT_DLLS) \
	downloads/RageOpenV \
	downloads/GameplayFixesV \
	downloads/EnhancedNativeTrainer \
	downloads/InversePower \
	downloads/All-MP-Vehicles-in-SP \
	downloads/OnlineWeaponPersistentSave \
	downloads/Persistence3 \
	downloads/AdvancedCustomBlips \
	downloads/BlipLimitFix \
	downloads/CollectiblesOnMap \
	downloads/OIVPackageInstaller \
	downloads/DriveV \
	drivev-optional-ai/DriveV-Optional-AI.oiv \
	drivev-bike-tc/DriveV-BikeTC.oiv \
	downloads/VRemastered \
	downloads/ForestsOfSA \
	vegetation/Vegetation-DLC.oiv \
	underwater-perf-fix/Underwater-Perf-Fix.oiv

.PHONY: install
install: scripthookv shvdn rageopenv gameplayfixesv ent inversepower all-mp-vehicles ammunation online-weapon-persistent-save persistence3 random-plates advanced-custom-blips blip-limit-fix collectibles-on-map oiv

# Script / ASI {{{
# ================

.PHONY: scripthookv
scripthookv: downloads/ScriptHookV
	cp $</bin/ScriptHookV.dll \
		$</bin/dinput8.dll \
		$</bin/xinput1_4.dll \
		$</bin/args.txt \
		"$(GAME)/"

downloads/ScriptHookV:
	mkdir -p downloads
	curl -fsSL -e https://www.dev-c.com/gtav/scripthookv/ https://www.dev-c.com/files/ScriptHookV_3889.0_1158.13.zip -o $@.zip
	unar -q -f -D -nq -o $@.tmp $@.zip
	mv $@.tmp $@
	rm $@.zip

.PHONY: shvdn
shvdn: downloads/ScriptHookVDotNet
	cp $</ScriptHookVDotNet-Loader.asi \
		$</ScriptHookVDotNet-Loader.pdb \
		$</ScriptHookVDotNet.dll \
		$</ScriptHookVDotNet.pdb \
		$</ScriptHookVDotNet2.dll \
		$</ScriptHookVDotNet2.pdb \
		$</ScriptHookVDotNet3.dll \
		$</ScriptHookVDotNet3.pdb \
		"$(GAME)/"
	sed -e 's/^ReloadKeyBinding=.*/ReloadKeyBinding=OemCloseBrackets/' \
		-e 's/^ConsoleKeyBinding=.*/ConsoleKeyBinding=None/' \
		$</ScriptHookVDotNet.ini > "$(GAME)/ScriptHookVDotNet.ini"

downloads/ScriptHookVDotNet:
	mkdir -p downloads
	curl -fsSL https://github.com/scripthookvdotnet/scripthookvdotnet-nightly/releases/download/v3.7.0-nightly.220/ScriptHookVDotNet-v3.7.0-nightly.220.zip -o $@.zip
	unar -q -f -D -nq -o $@.tmp $@.zip
	mv $@.tmp $@
	rm $@.zip

.PHONY: rageopenv
rageopenv: downloads/RageOpenV
	cp $</RageOpenV.asi "$(GAME)/"

downloads/RageOpenV:
	mkdir -p downloads
	curl -fsSL https://files.gta5-mods.com/uploads/rageopenv/01f55f-RageOpenV.zip -o $@.zip
	unar -q -f -D -nq -o $@.tmp $@.zip
	mv $@.tmp $@
	rm $@.zip

.PHONY: gameplayfixesv
gameplayfixesv: downloads/GameplayFixesV
	sed -E 's/^(DisableAssistedMovement|HideMinimapFog|MinimapSpeedometer|MergeHealthAndArmour|DisableWrithe|DisableHurt|DisableShootFromGround) = true/\1 = false/' \
		$</GameplayFixesV.ini > "$(GAME)/GameplayFixesV.ini"
	cp $</GameplayFixesV.asi "$(GAME)/"

downloads/GameplayFixesV:
	mkdir -p downloads
	curl -fsSL https://files.gta5-mods.com/uploads/gameplayfixesv/4d7712-GameplayFixesV-v3.4.zip -o $@.zip
	unar -q -f -D -nq -o $@.tmp $@.zip
	mv $@.tmp $@
	rm $@.zip

.PHONY: ent
ent: downloads/EnhancedNativeTrainer ent-db
	cp $</EnhancedNativeTrainer.asi "$(GAME)/"
	rsync -a --exclude=.DS_Store "$</Enhanced Native Trainer/" "$(GAME)/Enhanced Native Trainer/"
	sed 's/function="KEY_TOGGLE_AIRBRAKE" button1="[^"]*" button2="[^"]*"/function="KEY_TOGGLE_AIRBRAKE" button1="NONE" button2="NONE"/' \
		"$</Enhanced Native Trainer/ent-config.xml" > "$(GAME)/Enhanced Native Trainer/ent-config.xml"

# Stop ENT from persisting featureSnow=0, which forces weather to CLEAR ("Snow Disabled") on save load
.PHONY: ent-db
ent-db:
	@if [ -f "$(ENT_DB)" ]; then \
		sqlite3 "$(ENT_DB)" "\
			DELETE FROM ENT_FEATURE_ENABLEMENT WHERE FEATURE_NAME = 'featureSnow' AND FEATURE_ENABLED = 0; \
			CREATE TRIGGER IF NOT EXISTS ent_skip_snow_false \
			AFTER INSERT ON ENT_FEATURE_ENABLEMENT \
			WHEN NEW.FEATURE_NAME = 'featureSnow' AND NEW.FEATURE_ENABLED = 0 \
			BEGIN \
				DELETE FROM ENT_FEATURE_ENABLEMENT WHERE FEATURE_NAME = 'featureSnow' AND FEATURE_ENABLED = 0; \
			END; \
			CREATE TRIGGER IF NOT EXISTS ent_skip_snow_false_upd \
			AFTER UPDATE ON ENT_FEATURE_ENABLEMENT \
			WHEN NEW.FEATURE_NAME = 'featureSnow' AND NEW.FEATURE_ENABLED = 0 \
			BEGIN \
				DELETE FROM ENT_FEATURE_ENABLEMENT WHERE FEATURE_NAME = 'featureSnow' AND FEATURE_ENABLED = 0; \
			END;"; \
	else \
		echo "Note: ent.db not found yet — re-run 'make ent-db' after launching GTA V once"; \
	fi

downloads/EnhancedNativeTrainer:
	mkdir -p downloads
	curl -fsSL https://files.gta5-mods.com/uploads/enhanced-native-trainer-zemanez-and-others/2dd841-EnhancedNativeTrainer-58.0-hotfix%201.zip -o $@.zip
	unar -q -f -D -nq -o $@.tmp $@.zip
	mv $@.tmp $@
	rm $@.zip

.PHONY: inversepower
inversepower: downloads/InversePower
	cp $</InversePower.asi "$(GAME)/"
	sed -e 's/^AngleEnd = .*/AngleEnd = 15.0/' \
		-e 's/^AngleEndTorqueMod = .*/AngleEndTorqueMod = 2.5/' \
		$</InversePower.ini > "$(GAME)/InversePower.ini"

downloads/InversePower:
	mkdir -p downloads
	curl -fsSL https://files.gta5-mods.com/uploads/inversepower/cae8c0-InversePower_Release-2.0.0.zip -o $@.zip
	unar -q -f -D -nq -o $@.tmp $@.zip
	mv $@.tmp $@
	rm $@.zip

.PHONY: all-mp-vehicles
all-mp-vehicles: downloads/All-MP-Vehicles-in-SP
	mkdir -p "$(GAME)/scripts"
	rsync -a --exclude=.DS_Store $</scripts/ "$(GAME)/scripts/"
	sed -e 's/^blips = .*/blips = 0/' \
		-e 's/^traffic_cars_blips = .*/traffic_cars_blips = 0/' \
		$</scripts/AllMpVehiclesInSp.ini > "$(GAME)/scripts/AllMpVehiclesInSp.ini"

downloads/All-MP-Vehicles-in-SP:
	mkdir -p downloads
	curl -fsSL https://files.gta5-mods.com/uploads/all-mp-vehicles-in-sp/a7e45e-All-MP-Vehicles-in-SP-4.0.1.zip -o $@.zip
	unar -q -f -D -nq -o $@.tmp $@.zip
	mv $@.tmp $@
	rm $@.zip

$(SHVDN3): | downloads/ScriptHookVDotNet
	test -f $@

ammunation/AmmuNation.dll: ammunation/AmmuNation.3.cs
persistence3-blips/Persistence3Blips.dll: persistence3-blips/Persistence3Blips.cs
random-plates/RandomPlates.dll: random-plates/RandomPlates.cs

CSC := "$(WINE)" --bottle "$(BOTTLE)" "C:\windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" \
	-nologo -target:library -optimize+ -r:System.Windows.Forms.dll -r:$(SHVDN3)

$(SCRIPT_DLLS): $(SHVDN3)
	$(CSC) -out:$@ $(filter %.cs,$^)

.PHONY: online-weapon-persistent-save
online-weapon-persistent-save: downloads/OnlineWeaponPersistentSave
	mkdir -p "$(GAME)/scripts/WeaponVehicleSavingSystem"
	@if [ ! -f "$(GAME)/scripts/WeaponVehicleSavingSystem/OnlineWeaponPersistentSave.ini" ]; then \
		sed -e 's/^ManualSaveKeyBinding=Ctrl+F11/ManualSaveKeyBinding=None/' \
			-e 's/^StartStopKeyBinding=Ctrl+F12/StartStopKeyBinding=None/' \
			-e 's/^AutoSnapshotWeapons=False/AutoSnapshotWeapons=True/' \
			 $</WeaponVehicleSavingSystem/OnlineWeaponPersistentSave.ini > "$(GAME)/scripts/WeaponVehicleSavingSystem/OnlineWeaponPersistentSave.ini"; \
	fi
	cp $</OnlineWeaponPersistentSave.dll "$(GAME)/scripts/"

downloads/OnlineWeaponPersistentSave:
	mkdir -p downloads
	curl -fsSL https://files.gta5-mods.com/uploads/online-weapon-persistent-save/336207-OnlineWeaponPersistentSave_GTAV_Mod.1.1.0.zip -o $@.zip
	unar -q -f -D -nq -o $@.tmp $@.zip
	mv $@.tmp $@
	rm $@.zip

.PHONY: ammunation
ammunation: ammunation/AmmuNation.dll
	mkdir -p "$(GAME)/scripts"
	cp $< "$(GAME)/scripts/"
	rm -f "$(GAME)/scripts/AmmuNation.3.cs"

.PHONY: random-plates
random-plates: random-plates/RandomPlates.dll
	mkdir -p "$(GAME)/scripts"
	cp $< "$(GAME)/scripts/"

.PHONY: persistence3
persistence3: downloads/Persistence3 persistence3-blips/Persistence3Blips.dll
	mkdir -p "$(GAME)/scripts"
	cp $</Persistence3.dll \
		$</Newtonsoft.Json.dll \
		persistence3-blips/Persistence3Blips.dll \
		"$(GAME)/scripts/"
	rm -f "$(GAME)/scripts/Persistence3Blips.cs"
	sed -e 's/^ShowBlips = .*/ShowBlips = False/' \
		$</Persistence3.ini > "$(GAME)/scripts/Persistence3.ini"
	rsync -a --exclude=.DS_Store $</Persistence3/ "$(GAME)/scripts/Persistence3/"

downloads/Persistence3:
	mkdir -p downloads
	curl -fsSL https://files.gta5-mods.com/uploads/persistence3/fb206b-Persistence3%201.1.2.zip -o $@.zip
	unar -q -f -D -nq -o $@.tmp $@.zip
	mv $@.tmp $@
	rm $@.zip

.PHONY: landmarks
landmarks: landmarks/locations.jsonl
	mkdir -p "$(GAME)/scripts"
	test ! -f "$(GAME)/scripts/Advanced Custom Blips.json" || \
		cp "$(GAME)/scripts/Advanced Custom Blips.json" "$(GAME)/scripts/Advanced Custom Blips.json.bak"
	cp $< "$(GAME)/scripts/Advanced Custom Blips.json"

.PHONY: advanced-custom-blips
advanced-custom-blips: downloads/AdvancedCustomBlips landmarks/locations.jsonl
	mkdir -p "$(GAME)/scripts"
	cp $</*/*Legacy/*nightly*/AdvancedCustomBlips.dll \
		$</*/*Legacy/*nightly*/INIFileParser.dll \
		$</*/*Legacy/*nightly*/LemonUI.SHVDN3.dll \
		"$(GAME)/scripts/"
	test -f "$(GAME)/scripts/Newtonsoft.Json.dll" || cp $</*/*Legacy/*nightly*/Newtonsoft.Json.dll "$(GAME)/scripts/"
	test -f "$(GAME)/scripts/Advanced Custom Blips.json" || \
		cp landmarks/locations.jsonl "$(GAME)/scripts/Advanced Custom Blips.json"

downloads/AdvancedCustomBlips:
	mkdir -p downloads
	curl -fsSL https://files.gta5-mods.com/uploads/advanced-custom-blips-fe7d9d03-1fc1-4088-9fae-005dc2b1a270/9c4ece-AdvancedCustomBlips_v4.3.1.7z -o $@.7z
	unar -q -f -D -nq -o $@.tmp $@.7z
	mv $@.tmp $@
	rm $@.7z

.PHONY: blip-limit-fix
blip-limit-fix: downloads/BlipLimitFix
	cp $</BlipLimitFix.asi $</BlipLimitFix.ini "$(GAME)/"

downloads/BlipLimitFix:
	mkdir -p downloads
	curl -fsSL https://github.com/rootBrz/gtav-blip-limit-fix/releases/download/v1.4.2/BlipLimitFix-Enhanced.zip -o $@.zip
	unar -q -f -D -nq -o $@.tmp $@.zip
	mv $@.tmp $@
	rm $@.zip

.PHONY: collectibles-on-map
collectibles-on-map: downloads/CollectiblesOnMap
	cp $</CollectiblesOnMap.asi $</CollectiblesOnMap.ini "$(GAME)/"

downloads/CollectiblesOnMap:
	mkdir -p downloads
	curl -fsSL https://github.com/rootBrz/collectibles-on-map-gta-5/releases/download/v1.1/Release.zip -o $@.zip
	unar -q -f -D -nq -o $@.tmp $@.zip
	mv $@.tmp $@
	rm $@.zip

# }}}

# OIV {{{
# =======

.PHONY: oiv
oiv: drivev drivev-optional-ai drivev-bike-tc

# For a clean VisualV install, swap the two pairs below.
all: nve-visualv/NVE-VisualV.oiv drivev-nve/DriveV-NVE.oiv vegetation/NVE-Conifers.oiv nve-bugfixes/NVE-Bugfixes.oiv
oiv: vegetation nve drivev-nve
# all: downloads/VisualV
# oiv: visualv vegetation

.PHONY: underwater-perf-fix
underwater-perf-fix: underwater-perf-fix/Underwater-Perf-Fix.oiv downloads/OIVPackageInstaller
	$(OIV) "Z:$(CURDIR)/$<"

underwater-perf-fix/Underwater-Perf-Fix.oiv: underwater-perf-fix/assembly.xml
	zip -qj $@ $<

# Razed's November 2026 Legacy single-player release.
downloads/NVE:
	mkdir -p downloads
	test -f $@.zip || (curl -fSL --retry 3 -C - 'https://pixeldrain.com/api/filesystem/Pb2K8FjB/NaturalVision%20Evolved%20-%20Single%20Player%20Package.zip?download' -o $@.zip.part && mv $@.zip.part $@.zip)
	unzip -oq $@.zip -d $@.tmp
	mv $@.tmp $@
	rm $@.zip

nve-visualv/NVE-VisualV.oiv: downloads/NVE downloads/VisualV nve-visualv/merge.py nve-visualv/assembly.xml underwater-perf-fix/assembly.xml
	python3 -B nve-visualv/merge.py "$</1. NaturalVision Installer - PART ONE.oiv" \
		"downloads/VisualV/installation via modPackage/VisualV.oiv" $@.tmp
	mv $@.tmp $@

# Reapply the overlay to an existing NVE install without reinstalling the world or add-ons.
.PHONY: nve-visualv
nve-visualv: nve-visualv/NVE-VisualV.oiv downloads/OIVPackageInstaller
	test -f "$(GAME)/mods/update/x64/dlcpacks/NVE/dlc.rpf"
	$(OIV) "Z:$(CURDIR)/$<"

drivev-nve/DriveV-NVE.oiv: downloads/DriveV downloads/NVE drivev-nve/merge.py drivev-nve/assembly.xml
	python3 -B drivev-nve/merge.py "$</Uninstall.oiv" "$</Install.oiv" \
		"downloads/NVE/1. NaturalVision Installer - PART ONE.oiv" $@.tmp
	mv $@.tmp $@

.PHONY: drivev-nve
drivev-nve: drivev-nve/DriveV-NVE.oiv downloads/OIVPackageInstaller
	$(OIV) "Z:$(CURDIR)/$<"

vegetation/NVE-Conifers.oiv: downloads/NVE vegetation/conifers.py vegetation/conifers.xml
	python3 -B vegetation/conifers.py "$</1. NaturalVision Installer - PART ONE.oiv" $@.tmp
	mv $@.tmp $@

.PHONY: nve-conifers
nve-conifers: vegetation/NVE-Conifers.oiv downloads/OIVPackageInstaller
	test -f "$(GAME)/mods/update/x64/dlcpacks/NVE_vegetation/dlc.rpf"
	$(OIV) "Z:$(CURDIR)/$<"
	python3 -B vegetation/conifers.py --verify "$(GAME)/mods/update/x64/dlcpacks/NVE_vegetation/dlc.rpf" $<

nve-bugfixes/NVE-Bugfixes.oiv nve-bugfixes/NVE-Bugfixes-Restore.oiv: downloads/NVE nve-bugfixes/patch.py nve-bugfixes/assembly.xml vegetation/conifers.py
	python3 -B -m nve-bugfixes.patch $(if $(findstring Restore,$@),--restore) "$</1. NaturalVision Installer - PART ONE.oiv" $@.tmp
	mv $@.tmp $@

.PHONY: nve-bugfixes nve-bugfixes-restore
nve-bugfixes: nve-bugfixes/NVE-Bugfixes.oiv
nve-bugfixes-restore: nve-bugfixes/NVE-Bugfixes-Restore.oiv
nve-bugfixes nve-bugfixes-restore: downloads/OIVPackageInstaller
	test -f "$(GAME)/mods/update/x64/dlcpacks/NVE_vehicles/dlc.rpf"
	$(OIV) "Z:$(CURDIR)/$(filter %.oiv,$^)"
	python3 -B -m nve-bugfixes.patch --verify "$(GAME)/mods/update/x64/dlcpacks/NVE_vehicles/dlc.rpf" $(filter %.oiv,$^)

.PHONY: nve nve-weapons
nve: downloads/OIVPackageInstaller nve-visualv/NVE-VisualV.oiv vegetation/NVE-Conifers.oiv nve-bugfixes/NVE-Bugfixes.oiv
	$(OIV) "Z:$(CURDIR)/downloads/NVE/1. NaturalVision Installer - PART ONE.oiv"
	$(OIV) "Z:$(CURDIR)/downloads/NVE/2. NaturalVision Installer - PART TWO.oiv"
	$(OIV) "Z:$(CURDIR)/downloads/NVE/3. NaturalVision Installer - PART THREE.oiv"
	$(OIV) "Z:$(CURDIR)/downloads/NVE/Optional Add-Ons/3. Parallax Roads and Pavement Overhaul/INSTALL - Parallax Roads and Pavement Overhaul.oiv"
	$(OIV) "Z:$(CURDIR)/downloads/NVE/Optional Add-Ons/6. Extra Vegetation (Heavy)/INSTALL - Extra Vegetation.oiv"
	$(OIV) "Z:$(CURDIR)/downloads/NVE/Optional Add-Ons/4. High-Quality Weapon Decals/INSTALL - High-Quality Weapon Decals.oiv"
	$(OIV) "Z:$(CURDIR)/downloads/NVE/Optional Add-Ons/5. NaturalVision Sounds Pack/INSTALL - NaturalVision Sounds Pack.oiv"
	$(MAKE) nve-visualv
	$(MAKE) nve-conifers
	$(MAKE) nve-bugfixes

nve-weapons: downloads/OIVPackageInstaller downloads/NVE
	test -f "$(GAME)/mods/update/x64/dlcpacks/NVE/dlc.rpf"
	$(OIV) "Z:$(CURDIR)/downloads/NVE/Optional Add-Ons/4. High-Quality Weapon Decals/INSTALL - High-Quality Weapon Decals.oiv"
	$(OIV) "Z:$(CURDIR)/downloads/NVE/Optional Add-Ons/5. NaturalVision Sounds Pack/INSTALL - NaturalVision Sounds Pack.oiv"

# Install sequentially because all three packages modify dlclist.xml.
.PHONY: vegetation
vegetation: downloads/OIVPackageInstaller downloads/VRemastered downloads/ForestsOfSA vegetation/Vegetation-DLC.oiv $(SHVDN3)
	$(OIV) "Z:$(CURDIR)/downloads/VRemastered/GTA V Remastered Enhanced v5.6.oiv"
	$(OIV) "Z:$(CURDIR)/downloads/ForestsOfSA/Forests of San Andreas (North) Revised v5.7.oiv"
	$(OIV) "Z:$(CURDIR)/downloads/ForestsOfSA/Forests of San Andreas (South) Revised v5.7.oiv"
	$(OIV) "Z:$(CURDIR)/vegetation/Vegetation-DLC.oiv"
	$(CSC) -out:"$(GAME_WIN)\scripts\FoSAShelter.dll" "$(GAME_WIN)\scripts\FoSAShelter.3.cs"
	rm "$(GAME)/scripts/FoSAShelter.3.cs"

# CodeWalker applies adds before removes in the upstream XML, deleting the new entries.
vegetation/Vegetation-DLC.oiv: vegetation/assembly.xml
	zip -qj $@ $<

downloads/VRemastered:
	mkdir -p downloads
	curl -fsSL https://files.gta5-mods.com/uploads/gta-v-remastered-enhanced/58b535-GTA%20V%20Remastered%20Enhanced%20v6.0-SP.zip -o $@.zip
	unzip -joq $@.zip 'GTA V Legacy/*v5.*.oiv' -d $@.tmp
	mv $@.tmp $@
	rm $@.zip

downloads/ForestsOfSA:
	mkdir -p downloads
	curl -fsSL https://files.gta5-mods.com/uploads/forests-of-san-andreas-revised/9f30c4-Forests%20of%20San%20Andreas%20Revised%20v6.0-SP.zip -o $@.zip
	unzip -joq $@.zip 'GTA V Legacy/*v5.*.oiv' -d $@.tmp
	mv $@.tmp $@
	rm $@.zip

# The entire mods directory belongs to this setup. Review loose files on OIV upgrades.
# ScriptHookV also installs dinput8.dll, so keep it for independently installed ASIs.
.PHONY: oiv-uninstall
oiv-uninstall:
	cd "$(GAME)" && test -f GTA5.exe && test -f update/update.rpf && \
		test ! -L scripts && test ! -L NVE && test ! -L NVE/Libraries && \
		test ! -L NVE/Libraries/DLSS && test ! -L NVE/Libraries/XeSS && \
		rm -rf mods && \
		rm -f scripts/FoSAShelter.3.cs scripts/FoSAShelter.dll \
			GTAV.HeapAdjuster.asi NVE.asi NVE.bin nvngx_dlss.dll D3D12Core.dll amd_fidelityfx_dx12.dll \
			NVE/Libraries/DLSS/nvngx_dlssg.dll NVE/Libraries/XeSS/libxess_fg.dll NVE/Libraries/XeSS/libxell.dll \
			"GTAV - RPH Launcher - RSG Version.bat" "GTAV - RPH Launcher - STEAM Version.bat"

.PHONY: drivev
drivev: downloads/OIVPackageInstaller downloads/DriveV
	$(OIV) "Z:$(CURDIR)/downloads/DriveV/Install.oiv"

.PHONY: drivev-optional-ai
drivev-optional-ai: drivev-optional-ai/DriveV-Optional-AI.oiv downloads/OIVPackageInstaller
	$(OIV) "Z:$(CURDIR)/$<"

.PHONY: drivev-bike-tc
drivev-bike-tc: drivev-bike-tc/DriveV-BikeTC.oiv downloads/OIVPackageInstaller
	$(OIV) "Z:$(CURDIR)/$<"

.PHONY: visualv
visualv: downloads/OIVPackageInstaller downloads/VisualV
	$(OIV) "Z:$(CURDIR)/downloads/VisualV/installation via modPackage/VisualV.oiv"
	$(MAKE) underwater-perf-fix

downloads/OIVPackageInstaller:
	mkdir -p downloads
	curl -fsSL https://files.gta5-mods.com/uploads/oiv-package-installer/37bcff-OIVPackageInstaller.zip -o $@.zip
	unar -q -f -D -nq -o $@.tmp $@.zip
	mv $@.tmp $@
	rm $@.zip

downloads/DriveV:
	mkdir -p downloads
	curl -fsSL https://files.gta5-mods.com/uploads/drive-v-realistic-driving-car-handling/6b9a30-DriveV%207.5.zip -o $@.zip
	unar -q -f -D -nq -o $@.tmp $@.zip
	mv $@.tmp $@
	rm $@.zip

drivev-optional-ai/DriveV-Optional-AI.oiv: downloads/DriveV drivev-optional-ai/assembly.xml
	rm -rf $@ $@.tmp && mkdir -p $@.tmp/content
	cp drivev-optional-ai/assembly.xml $@.tmp/
	cp "$</Optional AI improvements/vehicleaihandlinginfo.meta" $@.tmp/content/
	cd $@.tmp && zip -q -r ../$(notdir $@) assembly.xml content
	rm -rf $@.tmp

drivev-bike-tc/DriveV-BikeTC.oiv: downloads/DriveV drivev-bike-tc/patch.py drivev-bike-tc/assembly.xml
	python3 drivev-bike-tc/patch.py $</Install.oiv $@

downloads/VisualV:
	mkdir -p downloads
	curl -fsSL https://files.gta5-mods.com/uploads/visualv/e3b71c-VisualV%201.0.630.7z -o $@.7z
	unar -q -f -D -nq -o $@.tmp $@.7z
	mv $@.tmp $@
	rm $@.7z

# }}}
