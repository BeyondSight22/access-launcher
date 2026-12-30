plugins {
    id("com.android.application")
    id("org.jetbrains.kotlin.android")
}

android {
    namespace = "com.beyondsight.myfilingcabinet"
    compileSdk = 35

    defaultConfig {
        // Its own separate small app, like Windows. The launcher
        // opens it by this package name (debug builds carry the
        // .debug suffix, and the launcher checks both).
        applicationId = "com.beyondsight.myfilingcabinet"
        minSdk = 26
        targetSdk = 35
        versionCode = 1
        versionName = "0.1.0-android"
    }

    // Same stable test signing key as the launcher shell, from CI
    // secrets, so each Filing Cabinet APK installs over the last.
    // The key itself never lives in this repo.
    val signingKeystore = System.getenv("ANDROID_SIGNING_KEYSTORE")
    signingConfigs {
        if (!signingKeystore.isNullOrBlank()) {
            create("stableTest") {
                storeFile = file(signingKeystore)
                storePassword = System.getenv("ANDROID_SIGNING_PASSWORD")
                keyAlias = System.getenv("ANDROID_SIGNING_ALIAS")
                keyPassword = System.getenv("ANDROID_SIGNING_PASSWORD")
                storeType = "PKCS12"
            }
        }
    }

    buildTypes {
        debug {
            applicationIdSuffix = ".debug"
            versionNameSuffix = "-debug"
            if (!signingKeystore.isNullOrBlank()) {
                signingConfig = signingConfigs.getByName("stableTest")
            }
        }
        release {
            isMinifyEnabled = false
        }
    }
    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }
    kotlinOptions {
        jvmTarget = "17"
    }
}

dependencies {
    testImplementation("junit:junit:4.13.2")
}
