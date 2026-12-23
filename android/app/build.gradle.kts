plugins {
    id("com.android.application")
    id("org.jetbrains.kotlin.android")
    id("org.jetbrains.kotlin.plugin.compose")
    id("org.jetbrains.kotlin.plugin.serialization")
}

android {
    namespace = "ua.zp.svitlo"
    compileSdk = 35

    defaultConfig {
        applicationId = "dev.zgv2.zap"
        minSdk = 26
        targetSdk = 35
        versionCode = 1
        versionName = "1.0.0"
        // Where the app looks for updates: {base}/latest.json and {base}/zap-N.apk (Cloudflare R2, public r2.dev URL).
        buildConfigField("String", "UPDATE_BASE_URL", "\"${providers.gradleProperty("zapUpdateBaseUrl").get()}\"")
        buildConfigField("String", "API_BASE_URL", "\"${providers.gradleProperty("zapApiBaseUrl").get()}\"")
    }

    buildTypes {
        release {
            isMinifyEnabled = true
            proguardFiles(getDefaultProguardFile("proguard-android-optimize.txt"), "proguard-rules.pro")
            // Sideload-only: sign release with the debug key so `assembleRelease` gives an installable APK
            signingConfig = signingConfigs.getByName("debug")
        }
    }
    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }
    kotlinOptions { jvmTarget = "17" }
    buildFeatures { compose = true; buildConfig = true }
}

dependencies {
    // Last material3 with the Expressive APIs that still builds with compileSdk 35 / AGP 8 (1.5.0 stable needs SDK 37 + AGP 9.1).
    implementation("androidx.compose.material3:material3:1.5.0-alpha18")
    implementation("androidx.compose.material:material-icons-extended:1.7.8")
    implementation("androidx.graphics:graphics-shapes:1.1.0")
    implementation("androidx.activity:activity-compose:1.10.1")
    implementation("androidx.lifecycle:lifecycle-viewmodel-compose:2.9.1")
    implementation("androidx.lifecycle:lifecycle-runtime-compose:2.9.1")

    implementation("androidx.glance:glance-appwidget:1.1.1")
    implementation("androidx.glance:glance-material3:1.1.1")

    implementation("androidx.work:work-runtime-ktx:2.10.1")
    implementation("androidx.datastore:datastore-preferences:1.1.7")

    implementation("com.squareup.okhttp3:okhttp:4.12.0")
    implementation("org.jetbrains.kotlinx:kotlinx-serialization-json:1.8.1")
    implementation("org.jetbrains.kotlinx:kotlinx-coroutines-android:1.10.2")

    testImplementation("junit:junit:4.13.2")
}

// Every release build is also copied to svitlo-research/release/zap.apk
val copyApkToRelease by tasks.registering(Copy::class) {
    from(layout.buildDirectory.dir("outputs/apk/release")) { include("*.apk") }
    into(rootProject.layout.projectDirectory.dir("../release"))
    rename { "zap.apk" }
}
tasks.matching { it.name == "assembleRelease" }.configureEach { finalizedBy(copyApkToRelease) }
