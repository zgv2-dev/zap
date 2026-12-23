package ua.zp.svitlo

import android.app.Application
import android.app.NotificationManager
import ua.zp.svitlo.data.RefreshWorker
import ua.zp.svitlo.update.UpdateWorker

class SvitloApp : Application() {
    override fun onCreate() {
        super.onCreate()
        RefreshWorker.schedule(this)
        UpdateWorker.schedule(this)
        // The Now Bar notification was dropped in 3.5: remove its channels (and with them any posted notification).
        getSystemService(NotificationManager::class.java).run {
            listOf("light_now_v2", "live_status").forEach { deleteNotificationChannel(it) }
        }
    }
}
