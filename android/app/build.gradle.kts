plugins {
    id("com.android.application")
    id("org.jetbrains.kotlin.android")
}

android {
    namespace = "com.beyondsight.networklauncher"
    compileSdk = 35

    defaultConfig {
        applicationId = "com.beyondsight.networklauncher"
        // Galaxy A53 shipped with Android 12; Android 8 floor keeps
        // older phones in reach without losing TalkBack basics.
        minSdk = 26
        targetSdk = 35
        versionCode = 7
        versionName = "0.1.6-android-shell"
    }

    // Stable test signing key from CI secrets, so each Android
    // shell APK installs over the last and the in-app updater
    // works. Without the secrets (local builds) the normal debug
    // key is used. The key itself never lives in this repo.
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
