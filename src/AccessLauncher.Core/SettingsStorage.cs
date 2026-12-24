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

    private const string StartScreenKey = "start_screen";
    private const string NotesInitialFocusKey = "notes_initial_focus";
    private const string ConfirmBeforeDeleteNoteKey = "confirm_before_delete_note";
    private const string NotesSortOrderKey = "notes_sort_order";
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
    private const string BrailleClearOnOpenKey = "braille_clear_on_open";
    private const string BrowserStartPageKey = "browser_start_page";
    private const string BrowserSaveHistoryKey = "browser_save_history";
    private const string CalendarAnnounceTodayKey = "calendar_announce_today";
    private const string CalendarConfirmDeleteKey = "calendar_confirm_delete";
    private const string CalculatorDecimalPlacesKey = "calculator_decimal_places";
    private const string MailMessagesPerFolderKey = "mail_messages_per_folder";
    private const string MailConfirmDeleteKey = "mail_confirm_delete";
    private const string WordProcessorSaveFormatKey = "word_processor_save_format";
    private const string WordProcessorWordCountOnSaveKey = "word_processor_word_count_on_save";
    private const string AcnRegistrationSourceKey = "acn_registration_source";
    private const string AcnShowSignedInStatusKey = "acn_show_signed_in_status";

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

        if (values.TryGetValue(StartScreenKey, out var startScreenValue) &&
            Enum.TryParse<StartScreenOption>(startScreenValue, ignoreCase: true, out var startScreen))
        {
            settings.StartScreen = startScreen;
        }

        if (values.TryGetValue(NotesInitialFocusKey, out var notesInitialFocusValue) &&
            Enum.TryParse<NotesInitialFocusOption>(notesInitialFocusValue, ignoreCase: true, out var notesInitialFocus))
        {
            settings.NotesInitialFocus = notesInitialFocus;
        }

        if (values.TryGetValue(ConfirmBeforeDeleteNoteKey, out var confirmDeleteValue) &&
            bool.TryParse(confirmDeleteValue, out var confirmDelete))
        {
            settings.ConfirmBeforeDeleteNote = confirmDelete;
        }

        if (values.TryGetValue(NotesSortOrderKey, out var notesSortOrderValue) &&
            Enum.TryParse<NotesSortOrderOption>(notesSortOrderValue, ignoreCase: true, out var notesSortOrder))
        {
            settings.NotesSortOrder = notesSortOrder;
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

        if (values.TryGetValue(BrailleClearOnOpenKey, out var brailleClear) &&
            bool.TryParse(brailleClear, out var clearOnOpen))
        {
            settings.BrailleClearOnOpen = clearOnOpen;
        }

        if (values.TryGetValue(BrowserStartPageKey, out var browserStart) &&
            !string.IsNullOrWhiteSpace(browserStart))
        {
            settings.BrowserStartPage = browserStart;
        }
        if (values.TryGetValue(BrowserSaveHistoryKey, out var browserHistory) &&
            bool.TryParse(browserHistory, out var saveHistory))
        {
            settings.BrowserSaveHistory = saveHistory;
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

        if (values.TryGetValue(MailMessagesPerFolderKey, out var mailCount) &&
            int.TryParse(mailCount, out var messagesPerFolder))
        {
            settings.MailMessagesPerFolder = Math.Clamp(messagesPerFolder, 1, 500);
        }
        if (values.TryGetValue(MailConfirmDeleteKey, out var mailConfirm) &&
            bool.TryParse(mailConfirm, out var mailConfirmDelete))
        {
            settings.MailConfirmDelete = mailConfirmDelete;
        }

        if (values.TryGetValue(WordProcessorSaveFormatKey, out var wpFormat) &&
            !string.IsNullOrWhiteSpace(wpFormat))
        {
            settings.WordProcessorSaveFormat = wpFormat;
        }
        if (values.TryGetValue(WordProcessorWordCountOnSaveKey, out var wpCount) &&
            bool.TryParse(wpCount, out var countOnSave))
        {
            settings.WordProcessorWordCountOnSave = countOnSave;
        }
        if (values.TryGetValue(AcnRegistrationSourceKey, out var acnSource) &&
            !string.IsNullOrWhiteSpace(acnSource))
        {
            settings.AcnRegistrationSource = acnSource;
        }
        if (values.TryGetValue(AcnShowSignedInStatusKey, out var acnStatus) &&
            bool.TryParse(acnStatus, out var showStatus))
        {
            settings.AcnShowSignedInStatus = showStatus;
        }

        return settings;
    }

    public void SaveSettings(AppSettings settings)
    {
        EnsureDatabase();

        using var connection = CreateConnection();
        connection.Open();

        using var transaction = connection.BeginTransaction();

        UpsertSetting(connection, transaction, StartScreenKey, settings.StartScreen.ToString());
        UpsertSetting(connection, transaction, NotesInitialFocusKey, settings.NotesInitialFocus.ToString());
        UpsertSetting(connection, transaction, ConfirmBeforeDeleteNoteKey, settings.ConfirmBeforeDeleteNote.ToString());
        UpsertSetting(connection, transaction, NotesSortOrderKey, settings.NotesSortOrder.ToString());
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
        UpsertSetting(connection, transaction, BrailleClearOnOpenKey, settings.BrailleClearOnOpen.ToString());
        UpsertSetting(connection, transaction, BrowserStartPageKey, settings.BrowserStartPage);
        UpsertSetting(connection, transaction, BrowserSaveHistoryKey, settings.BrowserSaveHistory.ToString());
        UpsertSetting(connection, transaction, CalendarAnnounceTodayKey, settings.CalendarAnnounceToday.ToString());
        UpsertSetting(connection, transaction, CalendarConfirmDeleteKey, settings.CalendarConfirmDelete.ToString());
        UpsertSetting(connection, transaction, CalculatorDecimalPlacesKey, settings.CalculatorDecimalPlaces);
        UpsertSetting(connection, transaction, MailMessagesPerFolderKey, settings.MailMessagesPerFolder.ToString());
        UpsertSetting(connection, transaction, MailConfirmDeleteKey, settings.MailConfirmDelete.ToString());
        UpsertSetting(connection, transaction, WordProcessorSaveFormatKey, settings.WordProcessorSaveFormat);
        UpsertSetting(connection, transaction, WordProcessorWordCountOnSaveKey, settings.WordProcessorWordCountOnSave.ToString());
        UpsertSetting(connection, transaction, AcnRegistrationSourceKey, settings.AcnRegistrationSource);
        UpsertSetting(connection, transaction, AcnShowSignedInStatusKey, settings.AcnShowSignedInStatus.ToString());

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
