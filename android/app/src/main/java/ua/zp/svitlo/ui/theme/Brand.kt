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
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.graphics.vector.PathParser
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.em

/** The lightning "Z" of the ZAP wordmark, 100×120 viewport (same path as the launcher icon). */
const val Z_PATH = "M6,2 H96 V18 L58,52 H84 L32,100 H94 V118 H4 V102 L42,68 H16 L70,20 H6 Z"

val ZBolt: ImageVector = ImageVector.Builder("ZBolt", 100.dp, 120.dp, 100f, 120f).apply {
    addPath(PathParser().parsePathString(Z_PATH).toNodes(), fill = SolidColor(Color.Black))
}.build()

fun zAmber(dark: Boolean) = if (dark) Color(0xFFFFD27A) else Color(0xFFF2B544)

/** "ZAP": the bolt Z, then "AP" in Roboto Flex wght 950 / wdth 125, bottoms aligned. */
@Composable
fun Wordmark(height: Dp = 46.dp, modifier: Modifier = Modifier, textColor: Color = Color.Unspecified) {
    val amber = LocalPal.current.z
    val fontSize = with(LocalDensity.current) { (height * 1.24f).toSp() }
    // Z bottom on the text baseline; "AP" caps at 1.24× the Z's height read as the same height.
    Row(modifier) {
        Image(ZBolt, contentDescription = null, colorFilter = ColorFilter.tint(amber),
            modifier = Modifier.height(height).width(height * (100f / 120f)).alignBy { it.measuredHeight })
        Spacer(Modifier.width(height * 0.04f))
        Text("AP", color = textColor, modifier = Modifier.alignByBaseline(),
            style = TextStyle(fontFamily = FlexWord, fontSize = fontSize, letterSpacing = (-0.02).em, lineHeight = fontSize))
    }
}
