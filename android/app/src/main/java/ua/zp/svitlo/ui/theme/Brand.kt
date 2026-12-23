package ua.zp.svitlo.ui.theme

import androidx.compose.foundation.Image
import androidx.compose.foundation.isSystemInDarkTheme
import androidx.compose.foundation.layout.*
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.ColorFilter
import androidx.compose.ui.graphics.SolidColor
import androidx.compose.ui.unit.sp
import androidx.compose.ui.unit.TextUnit
import androidx.compose.ui.text.rememberTextMeasurer
import androidx.compose.ui.graphics.StrokeJoin
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.graphics.vector.PathParser
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.em

/** The app's name as the wordmark shows it (DEV may still pick "світлограф"). */
const val WORDMARK_TEXT = "Світлограф"

/** The soft bolt of the app icon, 100×120 units; drawn filled and stroked (12, round join). */
const val BOLT_PATH = "M64,2 L12,70 H46 L34,118 L88,46 H54 Z"

/** The bolt in a 112×132 box: the stroke overflows the path by 6 units on each side. */
val ZBolt: ImageVector = ImageVector.Builder("ZBolt", 112.dp, 132.dp, 112f, 132f).apply {
    addGroup(translationX = 6f, translationY = 6f)
    addPath(PathParser().parsePathString(BOLT_PATH).toNodes(), fill = SolidColor(Color.Black),
        stroke = SolidColor(Color.Black), strokeLineWidth = 12f, strokeLineJoin = StrokeJoin.Round)
    clearGroup()
}.build()

fun zAmber(dark: Boolean) = if (dark) Color(0xFFFFD27A) else Color(0xFFF2B544)

/** Roboto Flex wght 900 / wdth 112 for the wordmark text. */
private val WordFont = flex(900, 112f)
private const val CAP = 0.711f // Roboto Flex cap height / em

/**
 * The soft bolt (≈1.1× the cap height, centred on the caps), an 8-unit gap, then [WORDMARK_TEXT].
 * Shrinks the font below [fontSize] when the row is narrower than the word (360dp phones).
 */
@Composable
fun Wordmark(fontSize: TextUnit = 34.sp, modifier: Modifier = Modifier, textColor: Color = Color.Unspecified) =
    BoxWithConstraints(modifier) {
        val density = LocalDensity.current
        val measurer = rememberTextMeasurer()
        val base = TextStyle(fontFamily = WordFont, fontSize = fontSize, letterSpacing = (-0.01).em, lineHeight = fontSize)
        val textW = measurer.measure(WORDMARK_TEXT, base, maxLines = 1, softWrap = false).size.width
        val capPx = with(density) { fontSize.toPx() } * CAP
        val boltW = capPx * 1.1f * 112f / 132f * (1f + 8f / 112f) // bolt + its 8-unit gap
        val scale = (with(density) { maxWidth.toPx() } / (textW + boltW)).coerceAtMost(1f)
        val size = fontSize * scale
        val boltH = with(density) { (capPx * scale * 1.1f).toDp() }
        val sink = with(density) { ((boltH.toPx() - capPx * scale) / 2).toInt() } // bolt overhang below the baseline
        Row {
            Image(ZBolt, contentDescription = null, colorFilter = ColorFilter.tint(LocalPal.current.z),
                modifier = Modifier.height(boltH).width(boltH * (112f / 132f)).alignBy { it.measuredHeight - sink })
            Spacer(Modifier.width(boltH * (8f / 132f)))
            Text(WORDMARK_TEXT, color = textColor, maxLines = 1, softWrap = false, modifier = Modifier.alignByBaseline(),
                style = base.copy(fontSize = size, lineHeight = size))
        }
    }
