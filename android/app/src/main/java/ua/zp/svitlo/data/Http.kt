package ua.zp.svitlo.data

import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import okhttp3.FormBody
import okhttp3.OkHttpClient
import okhttp3.Request
import java.io.IOException
import java.util.concurrent.TimeUnit

internal object Http {
    val client: OkHttpClient = OkHttpClient.Builder()
        .connectTimeout(15, TimeUnit.SECONDS)
        .readTimeout(60, TimeUnit.SECONDS)
        .build()

    private const val UA = "Mozilla/5.0 (Android) SvitloZpWidget/1.0"

    suspend fun get(url: String, headers: Map<String, String> = emptyMap()): String =
        call(Request.Builder().url(url).apply { headers.forEach { (k, v) -> header(k, v) } })

    suspend fun postForm(url: String, form: Map<String, String>, headers: Map<String, String> = emptyMap()): String =
        call(Request.Builder().url(url).post(FormBody.Builder().apply { form.forEach { (k, v) -> add(k, v) } }.build())
            .apply { headers.forEach { (k, v) -> header(k, v) } })

    private suspend fun call(b: Request.Builder): String = withContext(Dispatchers.IO) {
        client.newCall(b.header("User-Agent", UA).build()).execute().use { r ->
            if (!r.isSuccessful) throw IOException("HTTP ${r.code}")
            r.body?.string() ?: throw IOException("Empty body")
        }
    }
}
