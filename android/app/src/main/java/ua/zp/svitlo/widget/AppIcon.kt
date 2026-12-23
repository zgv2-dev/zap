package ua.zp.svitlo.widget

import android.content.ComponentName
import android.content.Context
import android.content.pm.PackageManager
import ua.zp.svitlo.ui.theme.ZapThemeId

/** Switches the launcher icon to the theme's colours by enabling its activity-alias (manifest) and disabling the rest. */
object AppIcon {
    fun apply(ctx: Context, theme: ZapThemeId) {
        val pm = ctx.packageManager
        fun component(t: ZapThemeId) = ComponentName(ctx, "ua.zp.svitlo.${t.alias}")
        // Enable the new one first so the app never has zero launcher entries.
        pm.setComponentEnabledSetting(component(theme), PackageManager.COMPONENT_ENABLED_STATE_ENABLED, PackageManager.DONT_KILL_APP)
        ZapThemeId.entries.filter { it != theme }.forEach {
            pm.setComponentEnabledSetting(component(it), PackageManager.COMPONENT_ENABLED_STATE_DISABLED, PackageManager.DONT_KILL_APP)
        }
    }
}
