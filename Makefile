.DELETE_ON_ERROR:
.PHONY: all screenshots
all: screenshots

shots := boulevard.jpg cabins.jpg canyon.jpg canyon-descent.jpg coast.jpg cockpit.jpg \
     desert-flight.jpg downtown.jpg eastern-motel.jpg forest.jpg gas-station.jpg \
     helicopter-dusk.jpg helicopter-sunset.jpg highway.jpg lake-parachute.jpg \
     lakeside.jpg neon-storefronts.jpg pier.jpg ridgeline.jpg sawmill.jpg \
     seaplane.jpg seaplane-dock.jpg shore-open-water.jpg shore-pines.jpg \
     takeoff.jpg underwater-rays.jpg underwater-reach.jpg underwater-sunset.jpg \
     underwater-surface.jpg vespucci.jpg white-bird.jpg

screenshots: $(addprefix screenshots/,$(shots))

# Zero-based frame within the clip at 30 fps. Keep the full frame, HUD included.
frame = mkdir -p $(@D) && ffmpeg -v error -y -i $< -frames:v 1 -vf "select=eq(n\,$1),\
        scale=iw:ih:in_color_matrix=bt709:in_range=tv:out_range=full,format=rgb24" \
        -compression_level 3 $@

screenshots/boulevard.png:          clips/boulevard.mp4          Makefile ; $(call frame,169)
screenshots/cabins.png:             clips/cabins.mp4             Makefile ; $(call frame,172)
screenshots/canyon.png:             clips/canyon.mp4             Makefile ; $(call frame,208)
screenshots/canyon-descent.png:     clips/canyon-descent.mp4     Makefile ; $(call frame,151)
screenshots/coast.png:              clips/coast.mp4              Makefile ; $(call frame,221)
screenshots/cockpit.png:            clips/cockpit.mp4            Makefile ; $(call frame,108)
screenshots/desert-flight.png:      clips/desert-flight.mp4      Makefile ; $(call frame,169)
screenshots/downtown.png:           clips/downtown.mp4           Makefile ; $(call frame,87)
screenshots/eastern-motel.png:      clips/eastern-motel.mp4      Makefile ; $(call frame,127)
screenshots/forest.png:             clips/forest.mp4             Makefile ; $(call frame,162)
screenshots/gas-station.png:        clips/gas-station.mp4        Makefile ; $(call frame,198)
screenshots/helicopter-dusk.png:    clips/helicopter-dusk.mp4    Makefile ; $(call frame,195)
screenshots/helicopter-sunset.png:  clips/helicopter-sunset.mp4  Makefile ; $(call frame,128)
screenshots/highway.png:            clips/highway.mp4            Makefile ; $(call frame,157)
screenshots/lake-parachute.png:     clips/lake-parachute.mp4     Makefile ; $(call frame,121)
screenshots/lakeside.png:           clips/lakeside.mp4           Makefile ; $(call frame,443)
screenshots/neon-storefronts.png:   clips/neon-storefronts.mp4   Makefile ; $(call frame,161)
screenshots/pier.png:               clips/pier.mp4               Makefile ; $(call frame,163)
screenshots/ridgeline.png:          clips/ridgeline.mp4          Makefile ; $(call frame,132)
screenshots/sawmill.png:            clips/sawmill.mp4            Makefile ; $(call frame,137)
screenshots/seaplane.png:           clips/seaplane.mp4           Makefile ; $(call frame,191)
screenshots/seaplane-dock.png:      clips/seaplane-dock.mp4      Makefile ; $(call frame,314)
screenshots/shore-open-water.png:   clips/shore.mp4              Makefile ; $(call frame,154)
screenshots/shore-pines.png:        clips/shore.mp4              Makefile ; $(call frame,195)
screenshots/takeoff.png:            clips/takeoff.mp4            Makefile ; $(call frame,163)
screenshots/underwater-rays.png:    clips/underwater-rays.mp4    Makefile ; $(call frame,170)
screenshots/underwater-reach.png:   clips/underwater-reach.mp4   Makefile ; $(call frame,141)
screenshots/underwater-sunset.png:  clips/underwater-sunset.mp4  Makefile ; $(call frame,126)
screenshots/underwater-surface.png: clips/underwater-surface.mp4 Makefile ; $(call frame,158)
screenshots/vespucci.png:           clips/vespucci.mp4           Makefile ; $(call frame,444)
screenshots/white-bird.png:         clips/white-bird.mp4         Makefile ; $(call frame,135)

screenshots/%.jpg: screenshots/%.png Makefile
	magick $< -filter Lanczos -resize 1920x1080 -strip -sampling-factor 4:4:4 -quality 92 $@

# Render each shot with uncompressed audio so AAC padding only occurs once.
.PHONY: video
video:
	@set -eu; \
	tmp=$$(mktemp -d .showcase.XXXXXX); \
	trap 'rm -rf "$$tmp"' EXIT; \
	shot() { \
		clip=$$1; gain=$$4; fade=$${5:-0.12}; \
		start=$$(awk "BEGIN {printf \"%.6f\", $$2 / 30}"); \
		length=$$(awk "BEGIN {printf \"%.6f\", int($$3 * 30 + 0.5) / 30}"); \
		out=$$(awk "BEGIN {printf \"%.6f\", $$length - $$fade}"); \
		echo "Rendering $$clip"; \
		ffmpeg -v error -hwaccel videotoolbox -ss "$$start" -i "clips/$$clip.mp4" -t "$$length" \
			-c:v hevc_videotoolbox -b:v 35M -tag:v hvc1 \
			-colorspace bt709 -color_primaries bt709 -color_trc bt709 \
			-af "volume=$${gain}dB,afade=t=in:d=0.05,afade=t=out:st=$$out:d=$$fade" \
			-c:a pcm_s16le "$$tmp/$$clip.mov"; \
		echo "file $$clip.mov" >> "$$tmp/list"; \
	}; \
	:     clip               frame seconds  dB fade; \
	shot  coast                103   4       3; \
	shot  seaplane              79   4       5; \
	shot  sawmill              128   4.5     3; \
	shot  downtown              52   5.2     3; \
	shot  desert-flight        153   3       5; \
	shot  vespucci             426   4       5; \
	shot  underwater-sunset     33   3.5     5; \
	shot  lake-parachute        70   4       5; \
	shot  cockpit               87   3.5     5; \
	shot  lakeside             115   4       5; \
	shot  gas-station          136   4.5     7; \
	shot  canyon-descent       121   4      10; \
	shot  neon-storefronts      64   5       5; \
	shot  seaplane-dock        178   5.833  10; \
	shot  takeoff               87   3.5     5; \
	shot  eastern-motel         79   4       5; \
	shot  pier                 105   4.5     1; \
	shot  forest               103   3.5     3; \
	shot  helicopter-dusk      141   5       5  0.8; \
	ffmpeg -v error -f concat -i "$$tmp/list" -c:v copy -tag:v hvc1 \
		-c:a aac -b:a 192k -movflags +faststart "$$tmp/showcase.mp4"; \
	mv "$$tmp/showcase.mp4" showcase.mp4
