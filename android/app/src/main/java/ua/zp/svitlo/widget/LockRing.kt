package ua.zp.svitlo.widget

import android.graphics.*
import ua.zp.svitlo.data.Power

/**
 * Bitmap for the One UI lock-screen widget. Monotone white: One UI tints it, so states differ by alpha and fill only.
 * 24 h ring (midnight at the top, clockwise): power on opaque, possible outage half, off faint; runs meet flush,
 * gaps only at midnight and around the "now" line. Behind the centre text a light bulb (filled when on, outline
 * when off, lower half filled when possible); the text gets a transparent outline so the bulb never touches it.
 */
object LockRing {
    enum class Bulb { ON, OFF, MAYBE, NONE }

    fun draw(power: (minuteOfDay: Int) -> Power?, nowMinute: Int, bulb: Bulb, centre: String, px: Int = 240): Bitmap {
        val bmp = Bitmap.createBitmap(px, px, Bitmap.Config.ARGB_8888)
        val c = Canvas(bmp)
        val stroke = px * 0.11f
        drawBulb(c, px, bulb)
        drawRing(c, px, stroke, power)
        clearLine(c, px / 2f, 0f, px / 2f, stroke * 2.2f, stroke * 0.24f) // midnight gap
        drawNow(c, px, stroke, nowMinute)
        drawCentre(c, px, centre)
        return bmp
    }

    private fun alpha(p: Power?) = when (p) { Power.ON -> 0xFF; Power.MAYBE -> 0x99; else -> 0x40 }

    private fun drawRing(c: Canvas, px: Int, stroke: Float, power: (Int) -> Power?) {
        val r = RectF(stroke, stroke, px - stroke, px - stroke)
        val p = Paint(Paint.ANTI_ALIAS_FLAG).apply { style = Paint.Style.STROKE; strokeWidth = stroke; strokeCap = Paint.Cap.BUTT }
        var start = 0
        for (m in 10..1440 step 10) {
            if (m < 1440 && alpha(power(m)) == alpha(power(start))) continue
            p.color = (alpha(power(start)) shl 24) or 0xFFFFFF
            c.drawArc(r, start * 360f / 1440 - 90, (m - start) * 360f / 1440, false, p)
            start = m
        }
    }

    /** Radial tick ~2 dp thick, 1.6× the ring thickness long, with ~1.5 dp cleared on each side. */
    private fun drawNow(c: Canvas, px: Int, stroke: Float, nowMinute: Int) {
        val a = Math.toRadians(nowMinute * 360.0 / 1440 - 90)
        val cos = Math.cos(a).toFloat(); val sin = Math.sin(a).toFloat()
        val mid = px / 2f - stroke; val inner = mid - stroke * 0.8f; val outer = mid + stroke * 0.8f
        val x0 = px / 2f + inner * cos; val y0 = px / 2f + inner * sin; val x1 = px / 2f + outer * cos; val y1 = px / 2f + outer * sin
        clearLine(c, x0, y0, x1, y1, stroke * 0.8f)
        c.drawLine(x0, y0, x1, y1, Paint(Paint.ANTI_ALIAS_FLAG).apply {
            strokeWidth = stroke * 0.32f; strokeCap = Paint.Cap.ROUND; color = Color.WHITE
        })
    }

    private fun clearLine(c: Canvas, x0: Float, y0: Float, x1: Float, y1: Float, width: Float) =
        c.drawLine(x0, y0, x1, y1, Paint(Paint.ANTI_ALIAS_FLAG).apply {
            strokeWidth = width; strokeCap = Paint.Cap.ROUND; xfermode = PorterDuffXfermode(PorterDuff.Mode.CLEAR)
        })

    private fun drawCentre(c: Canvas, px: Int, text: String) {
        val paint = Paint(Paint.ANTI_ALIAS_FLAG).apply {
            typeface = Typeface.DEFAULT_BOLD; textSize = px * 0.22f; textAlign = Paint.Align.CENTER; color = Color.WHITE
        }
        val y = px / 2f - (paint.descent() + paint.ascent()) / 2
        c.drawText(text, px / 2f, y, Paint(paint).apply {
            style = Paint.Style.STROKE; strokeWidth = px * 0.06f; strokeJoin = Paint.Join.ROUND
            xfermode = PorterDuffXfermode(PorterDuff.Mode.CLEAR)
        })
        c.drawText(text, px / 2f, y, paint)
    }

    /** Bulb (no rays): on = filled ~42%, possible = outline + lower half filled ~28%, off / no schedule = outline ~16%. */
    private fun drawBulb(c: Canvas, px: Int, state: Bulb) {
        val u = px / 100f; val cx = px / 2f; val cy = px / 2f - 5 * u
        val glass = Path().apply { addCircle(cx, cy, 15 * u, Path.Direction.CW) }
        val neck = Path().apply { addRoundRect(RectF(cx - 8 * u, cy + 6 * u, cx + 8 * u, cy + 20 * u), 2 * u, 2 * u, Path.Direction.CW) }
        val base = Path().apply { addRoundRect(RectF(cx - 6 * u, cy + 23 * u, cx + 6 * u, cy + 27 * u), 2 * u, 2 * u, Path.Direction.CW) }
        val shape = Path().apply { op(glass, neck, Path.Op.UNION) }
        val a = when (state) { Bulb.ON -> 0x6B; Bulb.MAYBE -> 0x47; else -> 0x29 }
        val fill = Paint(Paint.ANTI_ALIAS_FLAG).apply { color = (a shl 24) or 0xFFFFFF }
        val line = Paint(fill).apply { style = Paint.Style.STROKE; strokeWidth = 2.4f * u; strokeJoin = Paint.Join.ROUND }
        when (state) {
            Bulb.ON -> { c.drawPath(shape, fill); c.drawPath(base, fill) }
            Bulb.MAYBE -> {
                c.save(); c.clipRect(0f, cy, px.toFloat(), px.toFloat()); c.drawPath(shape, fill); c.restore()
                c.drawPath(shape, line); c.drawPath(base, fill)
            }
            else -> { c.drawPath(shape, line); c.drawPath(base, line) }
        }
    }
}
