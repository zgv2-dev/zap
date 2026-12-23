package ua.zp.svitlo.widget

import android.util.TypedValue
import android.view.Gravity
import android.widget.RemoteViews
import androidx.compose.runtime.Composable
import androidx.compose.runtime.staticCompositionLocalOf
import androidx.compose.ui.graphics.toArgb
import androidx.glance.LocalContext
import androidx.glance.appwidget.AndroidRemoteViews
import androidx.glance.text.FontWeight
import androidx.glance.text.Text
import androidx.glance.text.TextAlign
import androidx.glance.text.TextStyle
import ua.zp.svitlo.R

/** Font chosen in the app; null = system font (plain Glance Text). */
val LocalWidgetFont = staticCompositionLocalOf<WidgetFont?> { null }

/**
 * Glance Text can't use a custom font, so with a bundled font the text becomes a RemoteViews
 * TextView whose layout sets android:fontFamily. Bold → the font's heaviest weight, else SemiBold.
 */
@Composable
fun FText(text: String, style: TextStyle, maxLines: Int = Int.MAX_VALUE) {
    val font = LocalWidgetFont.current
    if (font == null) {
        Text(text, maxLines = maxLines, style = style)
        return
    }
    val ctx = LocalContext.current
    val layout = if (style.fontWeight == FontWeight.Bold) font.boldLayout else font.mediumLayout
    val rv = RemoteViews(ctx.packageName, layout).apply {
        setTextViewText(R.id.t, text)
        setTextViewTextSize(R.id.t, TypedValue.COMPLEX_UNIT_SP, style.fontSize?.value ?: 14f)
        // Resolved at render time; widget re-renders on settings change and every 15 min.
        setTextColor(R.id.t, style.color.getColor(ctx).toArgb())
        if (maxLines != Int.MAX_VALUE) setInt(R.id.t, "setMaxLines", maxLines)
        if (style.textAlign == TextAlign.End) setInt(R.id.t, "setGravity", Gravity.END)
    }
    AndroidRemoteViews(rv)
}
