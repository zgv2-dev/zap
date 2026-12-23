package ua.zp.svitlo.update

import android.app.PendingIntent
import android.content.Context
import android.content.Intent
import android.content.pm.PackageInstaller
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import kotlinx.serialization.Serializable
import kotlinx.serialization.json.Json
import okhttp3.CacheControl
import okhttp3.Request
import ua.zp.svitlo.BuildConfig
import ua.zp.svitlo.data.Http
import java.io.File
import java.io.IOException
import java.security.MessageDigest

/** {base}/latest.json, written by scripts/publish.sh. */
@Serializable
data class UpdateInfo(val versionCode: Int, val versionName: String, val apk: String, val sha256: String, val notes: String = "")

/** Self-update from the public R2 bucket: check, download + verify, hand to the system installer. Never installs silently. */
object Updates {
    private val json = Json { ignoreUnknownKeys = true }
    private val base get() = BuildConfig.UPDATE_BASE_URL.trimEnd('/')

    /** The newer version on the server, or null if this one is current. Always fetched fresh. */
    suspend fun check(): UpdateInfo? {
        val body = Http.get("$base/latest.json", mapOf("Cache-Control" to "no-cache"))
        return json.decodeFromString(UpdateInfo.serializer(), body).takeIf { it.versionCode > BuildConfig.VERSION_CODE }
    }

    /** Downloads into cacheDir/updates (older files removed) and checks the SHA-256. */
    suspend fun download(ctx: Context, info: UpdateInfo, onProgress: (Float) -> Unit): File = withContext(Dispatchers.IO) {
        val dir = File(ctx.cacheDir, "updates").apply { mkdirs(); listFiles()?.forEach { it.delete() } }
        val file = File(dir, info.apk.substringAfterLast('/'))
        val req = Request.Builder().url("$base/${info.apk}").cacheControl(CacheControl.FORCE_NETWORK).build()
        val digest = MessageDigest.getInstance("SHA-256")
        Http.client.newCall(req).execute().use { r ->
            if (!r.isSuccessful) throw IOException("HTTP ${r.code}")
            val body = r.body ?: throw IOException("Empty body")
            val total = body.contentLength().toFloat()
            var done = 0L
            body.byteStream().use { input ->
                file.outputStream().use { out ->
                    val buf = ByteArray(64 * 1024)
                    while (true) {
                        val n = input.read(buf); if (n < 0) break
                        out.write(buf, 0, n); digest.update(buf, 0, n); done += n
                        if (total > 0) onProgress(done / total)
                    }
                }
            }
        }
        val hex = digest.digest().joinToString("") { "%02x".format(it) }
        if (!hex.equals(info.sha256, ignoreCase = true)) { file.delete(); throw IOException("Контрольна сума не збігається") }
        file
    }

    /** Opens the system "update this app?" dialog via a PackageInstaller session (see [InstallReceiver]). */
    fun install(ctx: Context, apk: File) {
        val installer = ctx.packageManager.packageInstaller
        val params = PackageInstaller.SessionParams(PackageInstaller.SessionParams.MODE_FULL_INSTALL)
            .apply { setAppPackageName(ctx.packageName) }
        val id = installer.createSession(params)
        installer.openSession(id).use { s ->
            s.openWrite("zap.apk", 0, apk.length()).use { out -> apk.inputStream().use { it.copyTo(out) }; s.fsync(out) }
            val intent = Intent(ctx, InstallReceiver::class.java)
            val pi = PendingIntent.getBroadcast(ctx, id, intent, PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_MUTABLE)
            s.commit(pi.intentSender)
        }
    }
}
