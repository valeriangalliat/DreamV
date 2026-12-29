# DreamV media

Use the recording date for the Resolve project (`YYYY-MM-DD DreamV`) and
exports (`videos/YYYY-MM-DD-title`). Use separate timelines for edits that
share footage.

- Use 3840x2160 at 30 fps. Setting the timeline rate by script can leave
  playback at 24 fps and cause audio glitches. If so, ask me to set the
  playback frame rate to 30 in Project Settings.
- Ask me to set Bus 1 to +5 dB in Fairlight. The scripting API can't set
  the bus fader, and OTIO doesn't preserve it. Leave clip gain at 0 dB.
- Keep gameplay audio and hard picture cuts. Default to a centered
  four-frame Cross Fade 0 dB and a one-second audio fade at the end.
- Export locally with the YouTube 2160p preset. Disable normalization,
  proxies and upload. Save the OTIO alongside the MP4 in videos/.
