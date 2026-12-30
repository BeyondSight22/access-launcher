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
        versionCode = 2
        versionName = "0.1.1-android-shell"
    }

    buildTypes {
        debug {
            applicationIdSuffix = ".debug"
            versionNameSuffix = "-debug"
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
