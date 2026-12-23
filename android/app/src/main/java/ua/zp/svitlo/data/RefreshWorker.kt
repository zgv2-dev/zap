package ua.zp.svitlo.data

import android.content.Context
import androidx.work.*
import ua.zp.svitlo.widget.redrawAll
import java.util.concurrent.TimeUnit

/**
 * Runs every 15 min (WorkManager minimum): fetches the latest schedule of every saved queue and re-renders the widget so
 * the "now" marker and countdown stay current. The last result is kept only for offline display.
 */
class RefreshWorker(ctx: Context, params: WorkerParameters) : CoroutineWorker(ctx, params) {

    override suspend fun doWork(): Result {
        val queues = Prefs.get(applicationContext).places.map { it.queue }.distinct()
        // Always fetch: the operator changes schedules several times a day.
        val fetched = if (queues.isEmpty()) emptyMap() else runCatching { ScheduleRepository.fetchSchedules(queues) }.getOrDefault(emptyMap())
        val failed = fetched.size < queues.size
        Prefs.setSchedules(applicationContext, fetched)
        redrawAll(applicationContext)
        return if (failed && runAttemptCount < 3) Result.retry() else Result.success()
    }

    companion object {
        private val network = Constraints.Builder().setRequiredNetworkType(NetworkType.CONNECTED).build()

        fun schedule(ctx: Context) {
            val req = PeriodicWorkRequestBuilder<RefreshWorker>(15, TimeUnit.MINUTES).build() // no network constraint: still re-renders offline
            WorkManager.getInstance(ctx).enqueueUniquePeriodicWork("refresh", ExistingPeriodicWorkPolicy.KEEP, req)
        }

        fun refreshNow(ctx: Context) {
            val req = OneTimeWorkRequestBuilder<RefreshWorker>()
                .setConstraints(network)
                .build()
            WorkManager.getInstance(ctx).enqueueUniqueWork("refresh-now", ExistingWorkPolicy.REPLACE, req)
        }
    }
}
