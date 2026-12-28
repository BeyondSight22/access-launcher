using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Data.Sqlite;

namespace AccessLauncher;

public sealed class SettingsStorage : ISettingsStorage
{
    private const string SettingsTableSql = """
        CREATE TABLE IF NOT EXISTS app_settings (
            key TEXT PRIMARY KEY,
            value TEXT NOT NULL
        );
        """;

    private const string AnnounceStatusMessagesKey = "announce_status_messages";
    private const string AnnounceHintsOnScreenOpenKey = "announce_hints_on_screen_open";
    private const string ThemeNameKey = "theme_name";
    private const string VoiceGuidanceEnabledKey = "voice_guidance_enabled";
    private const string SpeechVoiceKey = "speech_voice";
    private const string SpeechRateKey = "speech_rate";
    private const string SpeechVolumeKey = "speech_volume";
    private const string ScreenReaderKey = "screen_reader";
    private const string InterfaceModeKey = "interface_mode";
    private const string UpdateCheckIntervalKey = "update_check_interval";
    private const string FileListLabelsKey = "file_list_labels";
    private const string MediaStartingVolumeKey = "media_starting_volume";
    private const string RecorderQualityKey = "recorder_quality";
    private const string RecorderPlayAfterKey = "recorder_play_after";
    private const string RecorderConfirmDeleteKey = "recorder_confirm_delete";
    private const string BrowserChoiceKey = "browser_choice";
    private const string MailChoiceKey = "mail_choice";
    private const string WordProcessorChoiceKey = "word_processor_choice";
    private const string RecorderChoiceKey = "recorder_choice";
    private const string PlayerChoiceKey = "player_choice";
    private const string EditorChoiceKey = "editor_choice";
    private const string CalendarAnnounceTodayKey = "calendar_announce_today";
    private const string CalendarConfirmDeleteKey = "calendar_confirm_delete";
    private const string CalculatorDecimalPlacesKey = "calculator_decimal_places";

    private readonly string _databasePath;

    public SettingsStorage(string databasePath)
    {
        _databasePath = databasePath;
    }

    public AppSettings LoadSettings()
    {
        EnsureDatabase();

        var settings = AppSettings.CreateDefault();
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        using var connection = CreateConnection();
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = """
            SELECT key, value
            FROM app_settings;
            """;

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            values[reader.GetString(0)] = reader.GetString(1);
        }


        if (values.TryGetValue(AnnounceStatusMessagesKey, out var announceStatusMessagesValue) &&
            bool.TryParse(announceStatusMessagesValue, out var announceStatusMessages))
        {
            settings.AnnounceStatusMessages = announceStatusMessages;
        }

        if (values.TryGetValue(AnnounceHintsOnScreenOpenKey, out var announceHintsValue) &&
            bool.TryParse(announceHintsValue, out var announceHints))
        {
            settings.AnnounceHintsOnScreenOpen = announceHints;
        }


        if (values.TryGetValue(ThemeNameKey, out var themeNameValue) &&
            !string.IsNullOrWhiteSpace(themeNameValue))
        {
            settings.ThemeName = themeNameValue;
        }

        if (values.TryGetValue(VoiceGuidanceEnabledKey, out var voiceGuidanceValue) &&
            bool.TryParse(voiceGuidanceValue, out var voiceGuidance))
        {
            settings.VoiceGuidanceEnabled = voiceGuidance;
        }

        if (values.TryGetValue(SpeechVoiceKey, out var speechVoiceValue))
        {
            settings.SpeechVoice = speechVoiceValue;
        }

        if (values.TryGetValue(SpeechRateKey, out var speechRateValue) &&
            int.TryParse(speechRateValue, out var speechRate))
        {
            settings.SpeechRate = speechRate;
        }

        if (values.TryGetValue(SpeechVolumeKey, out var speechVolumeValue) &&
            int.TryParse(speechVolumeValue, out var speechVolume))
        {
            settings.SpeechVolume = speechVolume;
        }

        if (values.TryGetValue(ScreenReaderKey, out var screenReaderValue) &&
            !string.IsNullOrWhiteSpace(screenReaderValue))
        {
            settings.ScreenReader = screenReaderValue;
        }

        if (values.TryGetValue(InterfaceModeKey, out var interfaceModeValue) &&
            !string.IsNullOrWhiteSpace(interfaceModeValue))
        {
            settings.InterfaceMode = interfaceModeValue;
        }

        if (values.TryGetValue(UpdateCheckIntervalKey, out var updateIntervalValue) &&
            !string.IsNullOrWhiteSpace(updateIntervalValue))
        {
            settings.UpdateCheckInterval = updateIntervalValue;
        }

        if (values.TryGetValue(FileListLabelsKey, out var fileLabelsValue) &&
            !string.IsNullOrWhiteSpace(fileLabelsValue))
        {
            settings.FileListLabels = fileLabelsValue;
        }

        if (values.TryGetValue(MediaStartingVolumeKey, out var mediaVolumeValue) &&
            int.TryParse(mediaVolumeValue, out var mediaVolume))
        {
            settings.MediaStartingVolume = Math.Clamp(mediaVolume, 0, 100);
        }

        if (values.TryGetValue(RecorderQualityKey, out var recorderQuality) &&
            !string.IsNullOrWhiteSpace(recorderQuality))
        {
            settings.RecorderQuality = recorderQuality;
        }
        if (values.TryGetValue(RecorderPlayAfterKey, out var recorderPlayAfter) &&
            bool.TryParse(recorderPlayAfter, out var playAfter))
        {
            settings.RecorderPlayAfter = playAfter;
        }
        if (values.TryGetValue(RecorderConfirmDeleteKey, out var recorderConfirm) &&
            bool.TryParse(recorderConfirm, out var recorderConfirmValue))
        {
            settings.RecorderConfirmDelete = recorderConfirmValue;
        }



        if (values.TryGetValue(BrowserChoiceKey, out var browserChoice))
        {
            settings.BrowserChoice = browserChoice;
        }
        if (values.TryGetValue(MailChoiceKey, out var mailChoice))
        {
            settings.MailChoice = mailChoice;
        }
        if (values.TryGetValue(WordProcessorChoiceKey, out var wordProcessorChoice))
        {
            settings.WordProcessorChoice = wordProcessorChoice;
        }
        if (values.TryGetValue(RecorderChoiceKey, out var recorderChoice))
        {
            settings.RecorderChoice = recorderChoice;
        }
        if (values.TryGetValue(PlayerChoiceKey, out var playerChoice))
        {
            settings.PlayerChoice = playerChoice;
        }
        if (values.TryGetValue(EditorChoiceKey, out var editorChoice))
        {
            settings.EditorChoice = editorChoice;
        }

        if (values.TryGetValue(CalendarAnnounceTodayKey, out var calToday) &&
            bool.TryParse(calToday, out var announceToday))
        {
            settings.CalendarAnnounceToday = announceToday;
        }
        if (values.TryGetValue(CalendarConfirmDeleteKey, out var calConfirm) &&
            bool.TryParse(calConfirm, out var calConfirmDelete))
        {
            settings.CalendarConfirmDelete = calConfirmDelete;
        }

        if (values.TryGetValue(CalculatorDecimalPlacesKey, out var calcPlaces) &&
            !string.IsNullOrWhiteSpace(calcPlaces))
        {
            settings.CalculatorDecimalPlaces = calcPlaces;
        }



        return settings;
    }

    public void SaveSettings(AppSettings settings)
    {
        EnsureDatabase();

        using var connection = CreateConnection();
        connection.Open();

        using var transaction = connection.BeginTransaction();

        UpsertSetting(connection, transaction, AnnounceStatusMessagesKey, settings.AnnounceStatusMessages.ToString());
        UpsertSetting(connection, transaction, AnnounceHintsOnScreenOpenKey, settings.AnnounceHintsOnScreenOpen.ToString());
        UpsertSetting(connection, transaction, ThemeNameKey, settings.ThemeName);
        UpsertSetting(connection, transaction, VoiceGuidanceEnabledKey, settings.VoiceGuidanceEnabled.ToString());
        UpsertSetting(connection, transaction, SpeechVoiceKey, settings.SpeechVoice);
        UpsertSetting(connection, transaction, SpeechRateKey, settings.SpeechRate.ToString());
        UpsertSetting(connection, transaction, SpeechVolumeKey, settings.SpeechVolume.ToString());
        UpsertSetting(connection, transaction, ScreenReaderKey, settings.ScreenReader);
        UpsertSetting(connection, transaction, InterfaceModeKey, settings.InterfaceMode);
        UpsertSetting(connection, transaction, UpdateCheckIntervalKey, settings.UpdateCheckInterval);
        UpsertSetting(connection, transaction, FileListLabelsKey, settings.FileListLabels);
        UpsertSetting(connection, transaction, MediaStartingVolumeKey, settings.MediaStartingVolume.ToString());
        UpsertSetting(connection, transaction, RecorderQualityKey, settings.RecorderQuality);
        UpsertSetting(connection, transaction, RecorderPlayAfterKey, settings.RecorderPlayAfter.ToString());
        UpsertSetting(connection, transaction, RecorderConfirmDeleteKey, settings.RecorderConfirmDelete.ToString());
        UpsertSetting(connection, transaction, BrowserChoiceKey, settings.BrowserChoice);
        UpsertSetting(connection, transaction, MailChoiceKey, settings.MailChoice);
        UpsertSetting(connection, transaction, WordProcessorChoiceKey, settings.WordProcessorChoice);
        UpsertSetting(connection, transaction, RecorderChoiceKey, settings.RecorderChoice);
        UpsertSetting(connection, transaction, PlayerChoiceKey, settings.PlayerChoice);
        UpsertSetting(connection, transaction, EditorChoiceKey, settings.EditorChoice);
        UpsertSetting(connection, transaction, CalendarAnnounceTodayKey, settings.CalendarAnnounceToday.ToString());
        UpsertSetting(connection, transaction, CalendarConfirmDeleteKey, settings.CalendarConfirmDelete.ToString());
        UpsertSetting(connection, transaction, CalculatorDecimalPlacesKey, settings.CalculatorDecimalPlaces);

        transaction.Commit();
    }

    private void EnsureDatabase()
    {
        var directory = Path.GetDirectoryName(_databasePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using var connection = CreateConnection();
        connection.Open();

        var create = connection.CreateCommand();
        create.CommandText = SettingsTableSql;
        create.ExecuteNonQuery();
    }

    private SqliteConnection CreateConnection()
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = _databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Default
        };

        return new SqliteConnection(builder.ToString());
    }

    private static void UpsertSetting(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string key,
        string value)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO app_settings (key, value)
            VALUES ($key, $value)
            ON CONFLICT(key) DO UPDATE SET value = excluded.value;
            """;
        command.Parameters.AddWithValue("$key", key);
        command.Parameters.AddWithValue("$value", value);
        command.ExecuteNonQuery();
    }
}
