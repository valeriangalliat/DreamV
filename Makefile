.DELETE_ON_ERROR:
.PHONY: all screenshots thumbnails
all: screenshots preview.jpg

# Source frames and their matching HUD removal patches are local.
frames := $(wildcard screenshots/source/*.png)
screenshots: $(patsubst screenshots/source/%.png,screenshots/%.jpg,$(frames))

screenshots/%.jpg: screenshots/source/%.png screenshots/patches/%.png Makefile
	magick $< screenshots/patches/$*.png -composite -filter Lanczos -resize 1920x1080 \
		-strip -sampling-factor 4:4:4 -quality 92 $@

vespucci := screenshots/source/vespucci.png screenshots/patches/vespucci.png

# GitHub preview
preview.jpg: $(vespucci) Makefile
	magick $(vespucci) -composite -filter Lanczos -resize 1920x1080 \
		-fill 'rgba(0,0,0,0.72)' -draw 'roundrectangle 58,58 202,159 24,24' \
		-fill white -draw 'polygon 113,81 113,136 160,108' \
		-strip -sampling-factor 4:4:4 -quality 92 $@

# YouTube thumbnails
thumbnails: videos/2026-12-26-showcase.jpg videos/2026-12-28-showcase-ii.jpg \
            videos/2026-12-28-rainy-night.jpg videos/2026-12-28-blaine-county.jpg

videos/m1-pro.png: videos/m1-pro.swift
	swift $< $@

videos/2026-12-26-showcase.png: $(vespucci)
	magick $(vespucci) -composite $@

# Keep the crops so the badge can be rebuilt after discarding the recordings.
# Arguments are the recording name, source timestamp and HUD-free crop.
crop = ffmpeg -v error -y -ss $2 -i "$(HOME)/Movies/$1.mp4" -frames:v 1 \
	-vf "crop=$3,scale=3840:2160:flags=lanczos:in_color_matrix=bt709:in_range=tv:out_range=full,format=rgb24" \
	-compression_level 3 $@

videos/2026-12-28-showcase-ii.png:
	$(call crop,2026-12-28 19-13-57,01:04:54,2880:1620:672:272)

videos/2026-12-28-rainy-night.png:
	$(call crop,2026-12-28 19-13-57,00:23:04.166667,3168:1782:664:226)

videos/2026-12-28-blaine-county.png:
	$(call crop,2026-12-28 16-36-49,00:27:54.5,3072:1728:662:262)

videos/%.jpg: videos/%.png videos/m1-pro.png Makefile
	magick $< videos/m1-pro.png -gravity northwest -geometry +80+72 -composite \
		-strip -quality 91 $@
