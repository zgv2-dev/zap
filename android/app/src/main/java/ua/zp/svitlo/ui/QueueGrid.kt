package ua.zp.svitlo.ui

import androidx.compose.foundation.clickable
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.interaction.collectIsPressedAsState
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import androidx.compose.animation.core.animateDpAsState
import androidx.compose.animation.core.animateFloatAsState
import androidx.compose.animation.animateColorAsState

val QUEUES = (1..6).flatMap { listOf("$it.1", "$it.2") }

/**
 * 6×2 connected grid (1.1–6.1 on top, 1.2–6.2 below): 48dp cells, 3dp gaps, 8dp corners, 24dp on
 * the grid's outer corners. Pressed cells squish to 0.9 and round off; the selected one is a primary pill.
 */
@OptIn(ExperimentalMaterial3ExpressiveApi::class)
@Composable
fun QueueGrid(selected: String?, onPick: (String) -> Unit) {
    Column(verticalArrangement = Arrangement.spacedBy(3.dp)) {
        listOf(1, 2).forEach { row ->
            Row(horizontalArrangement = Arrangement.spacedBy(3.dp)) {
                (1..6).forEach { col ->
                    val q = "$col.$row"
                    fun outer(c: Int, r: Int) = if (col == c && row == r) 24.dp else 8.dp
                    Cell(q, q == selected, outer(1, 1), outer(6, 1), outer(6, 2), outer(1, 2), Modifier.weight(1f)) { onPick(q) }
                }
            }
        }
    }
}

@OptIn(ExperimentalMaterial3ExpressiveApi::class)
@Composable
private fun Cell(q: String, selected: Boolean, tl: Dp, tr: Dp, br: Dp, bl: Dp, modifier: Modifier, onClick: () -> Unit) {
    val cs = MaterialTheme.colorScheme
    val src = remember { MutableInteractionSource() }
    val pressed by src.collectIsPressedAsState()
    val spatial = MaterialTheme.motionScheme.fastSpatialSpec<Dp>()
    val round = pressed || selected
    // Corners clamp at half the 48dp height, so 24dp is a full pill.
    @Composable fun corner(base: Dp) = animateDpAsState(if (round) 24.dp else base, spatial, label = "corner").value
    val shape = RoundedCornerShape(corner(tl), corner(tr), corner(br), corner(bl))
    val scale by animateFloatAsState(if (pressed) 0.9f else 1f, MaterialTheme.motionScheme.fastSpatialSpec(), label = "squish")
    val bg by animateColorAsState(if (selected) cs.primary else cs.surfaceContainerHigh, MaterialTheme.motionScheme.defaultEffectsSpec(), label = "bg")
    Surface(
        modifier.height(48.dp).graphicsLayer { scaleX = scale; scaleY = scale }
            .clickable(interactionSource = src, indication = null, onClick = onClick),
        shape = shape, color = bg, contentColor = if (selected) cs.onPrimary else cs.onSurface,
    ) {
        Box(contentAlignment = Alignment.Center) { Text(q, style = MaterialTheme.typography.titleMedium) }
    }
}
