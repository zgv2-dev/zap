// Renders the themed ZAP launcher icons (1024 px, opaque) into App/Assets.xcassets.
// Same soft bolt as Android res/drawable/ic_bolt_*.xml. Run from ios/: swift tools/make_icons.swift
import AppKit

let themes: [(String, UInt32, UInt32)] = [  // name, background, bolt
    ("warm", 0xFFD9BE, 0x3A1A05), ("pink", 0xFFD6E5, 0x5A1030), ("redblack", 0x0B0B0C, 0xFF2D36),
    ("bluey", 0xFFD500, 0x0057B7), ("neon", 0x070A08, 0x39FF6A), ("br2049", 0x1A1206, 0xFFB020),
    ("amoled", 0x000000, 0xFFFFFF), ("mint", 0xBFEBD8, 0x0A3324),
]

func cg(_ h: UInt32) -> CGColor {
    CGColor(srgbRed: CGFloat(h >> 16 & 0xFF) / 255, green: CGFloat(h >> 8 & 0xFF) / 255, blue: CGFloat(h & 0xFF) / 255, alpha: 1)
}

func render(bg: UInt32, bolt: UInt32) -> Data {
    let n = 1024
    let ctx = CGContext(data: nil, width: n, height: n, bitsPerComponent: 8, bytesPerRow: 0,
                        space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.noneSkipLast.rawValue)!
    ctx.setFillColor(cg(bg)); ctx.fill(CGRect(x: 0, y: 0, width: n, height: n))
    // Android's 108-unit canvas, y down, cropped to the 72-unit part a launcher mask shows (18 off each side);
    // bolt group translated (34, 30) and scaled 0.4.
    let k = CGFloat(n) / 72
    ctx.translateBy(x: 0, y: CGFloat(n)); ctx.scaleBy(x: k, y: -k); ctx.translateBy(x: -18, y: -18)
    ctx.translateBy(x: 34, y: 30); ctx.scaleBy(x: 0.4, y: 0.4)
    let p = CGMutablePath()
    p.addLines(between: [CGPoint(x: 64, y: 2), CGPoint(x: 12, y: 70), CGPoint(x: 46, y: 70), CGPoint(x: 34, y: 118),
                         CGPoint(x: 88, y: 46), CGPoint(x: 54, y: 46)])
    p.closeSubpath()
    ctx.setFillColor(cg(bolt)); ctx.setStrokeColor(cg(bolt))
    ctx.setLineWidth(12); ctx.setLineJoin(.round)
    ctx.addPath(p); ctx.drawPath(using: .fillStroke)
    return NSBitmapImageRep(cgImage: ctx.makeImage()!).representation(using: .png, properties: [:])!
}

let fm = FileManager.default
for (name, bg, bolt) in themes {
    let set = name == "warm" ? "AppIcon" : "AppIcon-\(name)"
    let dir = "App/Assets.xcassets/\(set).appiconset"
    try? fm.removeItem(atPath: dir)
    try! fm.createDirectory(atPath: dir, withIntermediateDirectories: true)
    try! render(bg: bg, bolt: bolt).write(to: URL(fileURLWithPath: "\(dir)/\(set).png"))
    let json = """
    {
      "images" : [ { "filename" : "\(set).png", "idiom" : "universal", "platform" : "ios", "size" : "1024x1024" } ],
      "info" : { "author" : "xcode", "version" : 1 }
    }

    """
    try! json.write(toFile: "\(dir)/Contents.json", atomically: true, encoding: .utf8)
}
print("ok")
