package ua.zp.svitlo.ui.theme

import androidx.compose.material3.Typography
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.Font
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontVariation
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.em
import androidx.compose.ui.unit.sp
import ua.zp.svitlo.R

@OptIn(androidx.compose.ui.text.ExperimentalTextApi::class)
/** Roboto Flex (variable, assets/licenses/robotoflex-OFL.txt) at a fixed weight and width. Falls back to the system font. */
fun flex(weight: Int, width: Float): FontFamily = FontFamily(
    Font(
        R.font.roboto_flex,
        weight = FontWeight(weight.coerceIn(1, 1000)),
        variationSettings = FontVariation.Settings(FontVariation.weight(weight), FontVariation.width(width)),
    ),
)

val FlexHeavy = flex(850, 110f)
val FlexWord = flex(950, 125f)
val FlexLight = flex(300, 120f)
private val FlexText = flex(450, 100f)
private val FlexMedium = flex(600, 100f)

/** Big live countdown: light, wide, tabular digits. */
val CountdownStyle = TextStyle(fontFamily = FlexLight, fontSize = 52.sp, lineHeight = 56.sp, fontFeatureSettings = "tnum", letterSpacing = (-0.01).em)

fun zapTypography(): Typography {
    val t = Typography()
    fun TextStyle.heavy() = copy(fontFamily = FlexHeavy, fontWeight = FontWeight(850))
    fun TextStyle.text() = copy(fontFamily = FlexText)
    fun TextStyle.medium() = copy(fontFamily = FlexMedium, fontWeight = FontWeight(600))
    return t.copy(
        displayLarge = t.displayLarge.heavy(), displayMedium = t.displayMedium.heavy(), displaySmall = t.displaySmall.heavy(),
        headlineLarge = t.headlineLarge.heavy(), headlineMedium = t.headlineMedium.heavy(), headlineSmall = t.headlineSmall.heavy(),
        titleLarge = t.titleLarge.heavy(), titleMedium = t.titleMedium.medium(), titleSmall = t.titleSmall.medium(),
        bodyLarge = t.bodyLarge.text(), bodyMedium = t.bodyMedium.text(), bodySmall = t.bodySmall.text(),
        labelLarge = t.labelLarge.medium(), labelMedium = t.labelMedium.medium(), labelSmall = t.labelSmall.medium(),
    )
}
