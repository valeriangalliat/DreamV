import AppKit

let bitmap = NSBitmapImageRep(
    bitmapDataPlanes: nil, pixelsWide: 900, pixelsHigh: 360,
    bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false,
    colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0
)!
NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: bitmap)

let badge = NSRect(x: 40, y: 40, width: 820, height: 280)
NSColor(white: 0.04, alpha: 0.81).setFill()
NSBezierPath(roundedRect: badge, xRadius: 64, yRadius: 64).fill()

// Apple's system font maps U+F8FF to the Apple logo.
let label = NSAttributedString(string: "\u{f8ff} M1 Pro", attributes: [
    .font: NSFont.systemFont(ofSize: 184, weight: .semibold),
    .foregroundColor: NSColor.white
])
let size = label.size()
label.draw(at: NSPoint(x: badge.midX - size.width / 2, y: badge.midY - size.height / 2))

let output = URL(fileURLWithPath: CommandLine.arguments[1])
try bitmap.representation(using: .png, properties: [:])!.write(to: output)
