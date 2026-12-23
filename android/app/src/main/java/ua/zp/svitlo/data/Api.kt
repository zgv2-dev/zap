package ua.zp.svitlo.data

import ua.zp.svitlo.BuildConfig

/** The ZAP API, the apps' single data source. See https://zap.zgv2.dev/developers. */
object Api {
    val BASE: String get() = BuildConfig.API_BASE_URL.trimEnd('/')
}
