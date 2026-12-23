package ua.zp.svitlo.data

import ua.zp.svitlo.BuildConfig

/** The Svitlograph API, the apps' single data source. See https://svitlograph.zgv2.dev/developers. */
object Api {
    val BASE: String get() = BuildConfig.API_BASE_URL.trimEnd('/')
}
