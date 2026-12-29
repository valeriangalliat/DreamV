#!/bin/sh
# Original Showcase I edit. Requires the local clips from December 26.
set -eu
cd "$(dirname "$0")/.."

# Keep audio uncompressed between shots so AAC padding only occurs once.
tmp=$(mktemp -d .showcase.XXXXXX)
trap 'rm -rf "$tmp"' EXIT
shot() {
	clip=$1; gain=$4; fade=${5:-0.12}
	start=$(awk "BEGIN {printf \"%.6f\", $2 / 30}")
	length=$(awk "BEGIN {printf \"%.6f\", int($3 * 30 + 0.5) / 30}")
	out=$(awk "BEGIN {printf \"%.6f\", $length - $fade}")
	echo "Rendering $clip"
	ffmpeg -v error -hwaccel videotoolbox -ss "$start" -i "clips/$clip.mp4" -t "$length" \
		-c:v hevc_videotoolbox -b:v 35M -tag:v hvc1 \
		-colorspace bt709 -color_primaries bt709 -color_trc bt709 \
		-af "volume=${gain}dB,afade=t=in:d=0.05,afade=t=out:st=$out:d=$fade" \
		-c:a pcm_s16le "$tmp/$clip.mov"
	echo "file $clip.mov" >> "$tmp/list"
}
#     clip               frame seconds  dB fade
shot  coast                103   4       3
shot  seaplane              79   4       5
shot  sawmill              128   4.5     3
shot  downtown              52   4.6     3
shot  desert-flight        153   3       5
shot  vespucci             426   4       5
shot  underwater-sunset     33   3.5     5
shot  lake-parachute        70   4       5
shot  cockpit               87   3.5     5
shot  lakeside             115   4       5
shot  gas-station          136   4.5     7
shot  canyon-descent       121   4      10
shot  neon-storefronts      64   5       5
shot  seaplane-dock        178   5.833  10
shot  takeoff               87   3.5     5
shot  eastern-motel         79   4       5
shot  pier                 105   4.5     1
shot  forest               103   3.5     3
shot  helicopter-dusk      141   5       5  0.8
ffmpeg -v error -f concat -i "$tmp/list" -c:v copy -tag:v hvc1 \
	-c:a aac -b:a 192k -movflags +faststart "$tmp/showcase.mp4"
mv "$tmp/showcase.mp4" videos/2026-12-26-showcase.mp4
