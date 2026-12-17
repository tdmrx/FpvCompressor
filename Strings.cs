using System.Globalization;

namespace FpvCompressor;

public enum QStatus { Pending, Processing, Error, Cancelled, Done }

/// <summary>Localization layer: every user-visible string is a property (compile-time-safe key) holding uk + en text.</summary>
public static class Loc
{
    public static string Lang { get; set; } = "uk";
    static bool Uk => Lang == "uk";
    static string P(string uk, string en) => Uk ? uk : en;

    public static string DetectDefault()
    {
        var c = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return c == "uk" || c == "ru" ? "uk" : "en";
    }

    public static string Normalize(string? lang) => lang == "uk" || lang == "en" ? lang : DetectDefault();

    // ---- plurals ----
    public static string Files(int n)
    {
        if (!Uk) return n == 1 ? "file" : "files";
        int m10 = n % 10, m100 = n % 100;
        if (m10 == 1 && m100 != 11) return "файл";
        if (m10 >= 2 && m10 <= 4 && (m100 < 12 || m100 > 14)) return "файли";
        return "файлів";
    }

    // ---- window / groups / tabs ----
    public static string AppTitle => P("FPV Compressor — стиснення відео (H.265)", "FPV Compressor — video compression (H.265)");
    public static string AskCancelExit => P("Йде стиснення. Скасувати і вийти?", "Compression is in progress. Cancel and exit?");
    public static string GSettings => P("Налаштування", "Settings");
    public static string GFiles => P("Файли", "Files");
    public static string GLog => P("Лог", "Log");
    public static string GResults => P("Результати", "Results");
    public static string GCmd => P("Команда ffmpeg (для копіювання)", "ffmpeg command (to copy)");
    public static string TabCpu => P("Процесор (якісніше)", "CPU (better quality)");
    public static string TabGpu => P("Відеокарта (у 10× швидше)", "GPU (10× faster)");
    public static string LangLabel => "🌐";

    // ---- settings tab ----
    public static string Preset => P("Пресет:", "Preset:");
    public static string CrfLabel => P("Рівень стиснення (CRF):", "Compression level (CRF):");
    public static string CrfHint => P("більше = менший файл, гірша якість (18–40)", "higher = smaller file, lower quality (18–40)");
    public static string Grain => P("Зберігати зерно/шум аналогової картинки", "Keep grain/noise of the analog picture");
    public static string Denoise => P("Шумодав:", "Denoise:");
    public static string[] DenoiseOptions => new[]
    {
        P("Вимк", "Off"), P("Слабкий (3:3:6:6)", "Weak (3:3:6:6)"), P("Сильний (4:4:8:8)", "Strong (4:4:8:8)"),
    };
    public static string Speed => P("Швидкість кодування:", "Encoding speed:");
    public static string SpeedHint => P("повільніше = трохи менший файл", "slower = slightly smaller file");
    public static string Mode => P("Режим:", "Mode:");
    public static string[] GpuModes => new[]
    {
        P("Постійна якість (CQP)", "Constant quality (CQP)"),
        P("Фіксований бітрейт (VBR)", "Fixed bitrate (VBR)"),
        P("Адаптивна якість (QVBR)", "Adaptive quality (QVBR)"),
    };
    public static string GpuLevel => P("Рівень стиснення:", "Compression level:");
    public static string GpuLevelHint => P("більше = менший файл, гірша якість (18–45)", "higher = smaller file, lower quality (18–45)");
    public static string GpuBitrate => P("Бітрейт, Мбіт/с:", "Bitrate, Mbit/s:");
    public static string GpuQvbr => P("Рівень якості (1–51):", "Quality level (1–51):");
    public static string Audio => P("Звук (потрібен, інакше Telegram покаже як GIF)", "Audio (keep it: Telegram shows videos without audio as GIF)");
    public static string AudioBitrate => P("Бітрейт звуку:", "Audio bitrate:");
    public static string Trim => P("Обрізка:", "Trim:");
    public static string From => P("від", "from");
    public static string To => P("до", "to");
    public static string TrimHint => P("сек або гг:хх:сс; порожньо = весь файл", "seconds or hh:mm:ss; empty = whole file");
    public static string OutDir => P("Окрема папка виводу:", "Separate output folder:");
    public static string OutDirHint => P("Без папки — поруч з оригіналом. Існуючі файли не перезаписуються (_1, _2…).", "No folder = next to the original. Existing files are never overwritten (_1, _2…).");

    // ---- files ----
    public static string DropZone => P("⬇  Перетягніть відеофайли сюди", "⬇  Drop video files here");
    public static string ColFile => P("Файл", "File");
    public static string ColSize => P("Розмір", "Size");
    public static string ColStatus => P("Статус", "Status");
    public static string ColSettings => P("Налаштування", "Settings");
    public static string ColDuration => P("Тривалість", "Duration");
    public static string ColMb => P("МБ", "MB");
    public static string ColPct => P("% оригіналу", "% of original");
    public static string BtnAdd => P("➕ Додати файли", "➕ Add files");
    public static string BtnRemove => P("✖ Видалити вибрані", "✖ Remove selected");
    public static string BtnClear => P("🗑 Очистити чергу", "🗑 Clear queue");
    public static string OpenTitle => P("Оберіть відео", "Select videos");
    public static string OpenFilter => P("Відео|*.mov;*.mp4;*.mkv;*.avi;*.m4v;*.ts;*.webm;*.mts;*.m2ts;*.wmv;*.flv|Усі файли|*.*",
                                         "Videos|*.mov;*.mp4;*.mkv;*.avi;*.m4v;*.ts;*.webm;*.mts;*.m2ts;*.wmv;*.flv|All files|*.*");
    public static string MbUnit => P("МБ", "MB");

    // ---- results ----
    public static string MenuOpen => P("Відкрити", "Open");
    public static string MenuShow => P("Показати в провіднику", "Show in Explorer");
    public static string MenuCopy => P("Копіювати файл в буфер", "Copy file to clipboard");
    public static string MenuRemove => P("Видалити зі списку", "Remove from list");
    public static string MenuDelete => P("🗑 Видалити з диску…", "🗑 Delete from disk…");
    public static string CopyHint => P("Перетягніть файл з цього списку в Telegram/провідник, або Ctrl+C → Ctrl+V.", "Drag a file from this list into Telegram/Explorer, or Ctrl+C → Ctrl+V.");
    public static string DeleteTitle => P("Видалення з диску", "Delete from disk");
    public static string AndMore(int n) => P($"… і ще {n}", $"… and {n} more");
    public static string DeleteOne(string names) => P(
        $"Видалити файл з диску?\n\n{names}\n\nФайл буде переміщено в Кошик.",
        $"Delete this file from disk?\n\n{names}\n\nThe file will be moved to the Recycle Bin.");
    public static string DeleteMany(int n, string names) => P(
        $"Видалити {n} {Files(n)} з диску?\n\n{names}\n\nФайли буде переміщено в Кошик.",
        $"Delete {n} {Files(n)} from disk?\n\n{names}\n\nThe files will be moved to the Recycle Bin.");
    public static string LogRecycled(string p) => P("Видалено в Кошик: ", "Moved to Recycle Bin: ") + p;
    public static string LogDeleteFail(string name, string err) => P($"Не вдалося видалити {name}: {err}", $"Failed to delete {name}: {err}");
    public static string LogOpenFail(string err) => P("Не вдалося відкрити: ", "Failed to open: ") + err;

    // ---- bottom / status ----
    public static string FileNone => P("Файл: —", "File: —");
    public static string FileName(string n) => P("Файл: ", "File: ") + n;
    public static string OverallNone => P("Загалом: —", "Total: —");
    public static string Overall(int done, int total) => P($"Загалом: {done}/{total}", $"Total: {done}/{total}");
    public static string OverallPct(int done, int total, double pct) => P($"Загалом: {done}/{total}  ({pct:0}%)", $"Total: {done}/{total}  ({pct:0}%)");
    public static string OverallCancelled(int done, int total) => P($"Скасовано ({done}/{total})", $"Cancelled ({done}/{total})");
    public static string OverallDone(int done, int total) => P($"Загалом: готово {done}/{total}", $"Total: done {done}/{total}");
    public static string BtnStart => P("▶  Стиснути", "▶  Compress");
    public static string BtnCancel => P("■ Скасувати", "■ Cancel");
    public static string CmdInvalid => P("(некоректний формат часу обрізки)", "(invalid trim time format)");

    public static string Status(QStatus s, int pct = 0) => s switch
    {
        QStatus.Pending => P("Очікує", "Pending"),
        QStatus.Processing => pct < 0 ? P("Обробка…", "Processing…") : P($"Обробка {pct}%", $"Processing {pct}%"),
        QStatus.Error => P("Помилка", "Error"),
        QStatus.Cancelled => P("Скасовано", "Cancelled"),
        _ => P("Готово", "Done"),
    };

    // ---- messages / log ----
    public static string QueueEmpty => P("Черга порожня — додайте файли.", "The queue is empty — add some files.");
    public static string BadTrim => P("Некоректний час обрізки. Формат: секунди (2.5) або гг:хх:сс; «до» має бути більше за «від».",
                                      "Invalid trim time. Format: seconds (2.5) or hh:mm:ss; \"to\" must be greater than \"from\".");
    public static string FfmpegMissing => P(
        "Не знайдено ffmpeg.exe або ffprobe.exe.\n\nПокладіть обидва файли поруч з FpvCompressor.exe або додайте їхню папку в PATH.\n\nЗавантажити ffmpeg для Windows: https://www.gyan.dev/ffmpeg/builds/ (release essentials) або https://github.com/BtbN/FFmpeg-Builds/releases",
        "ffmpeg.exe or ffprobe.exe not found.\n\nPut both files next to FpvCompressor.exe, or add their folder to PATH.\n\nDownload ffmpeg for Windows: https://www.gyan.dev/ffmpeg/builds/ (release essentials) or https://github.com/BtbN/FFmpeg-Builds/releases");
    public static string BadOutDir => P("Неможливо використати папку виводу.", "Cannot use the output folder.");
    public static string LogStartFail(string err) => P("Помилка запуску ffmpeg: ", "Failed to start ffmpeg: ") + err;
    public static string LogCancelled => P("Скасовано, частковий файл видалено.", "Cancelled, partial file deleted.");
    public static string LogExit(int code) => P($"ffmpeg завершився з кодом {code}:", $"ffmpeg exited with code {code}:");
    public static string GpuUnavailable => P("Відеокарта недоступна — спробуйте вкладку Процесор", "GPU unavailable — try the CPU tab");
    public static string LogDone(double mb, double pct, double inMb) => P(
        $"Готово: {mb:0.0} МБ ({pct:0.#}% від оригіналу {inMb:0.0} МБ)",
        $"Done: {mb:0.0} MB ({pct:0.#}% of original {inMb:0.0} MB)");
    public static string DnWeak => P(", шумодав сл.", ", denoise weak");
    public static string DnStrong => P(", шумодав сильн.", ", denoise strong");
    public static string NoAudio => P(", без звуку", ", no audio");

    // ---- presets ----
    public const string CustomId = "custom";
    public static string Custom => P("Власний", "Custom");
    public static string CustomDesc => P("Параметри налаштовані вручну.", "Settings adjusted manually.");

    public static string PresetName(string id) => Presets[id].Name;
    public static string PresetDesc(string id) => Presets[id].Desc;
    public static string PresetNameUk(string id) => Presets[id].NameUk;

    sealed record Entry(string NameUk, string NameEn, string DescUk, string DescEn)
    {
        public string Name => Uk ? NameUk : NameEn;
        public string Desc => Uk ? DescUk : DescEn;
    }

    static readonly Dictionary<string, Entry> Presets = new()
    {
        ["cpu1"] = new("1. Максимальна якість (~55% оригіналу)", "1. Maximum quality (~55% of original)",
            "Майже без втрат. Зерно/шум аналогової картинки збережені. Для архіву і монтажу.",
            "Nearly lossless. Analog grain/noise is preserved. For archive and editing."),
        ["cpu2"] = new("2. Трохи сильніше стиснення (~35%)", "2. Slightly stronger compression (~35%)",
            "Різниці з оригіналом майже не видно. Хороший універсальний варіант.",
            "Hardly any visible difference from the original. A good all-round choice."),
        ["cpu3"] = new("3. Помітно сильніше стиснення (~25%)", "3. Noticeably stronger compression (~25%)",
            "Дрібні деталі трохи м'якші, зерно збережене. Для пересилання.",
            "Fine details are a bit softer, grain is preserved. For sharing."),
        ["cpu3b"] = new("3б. Без імітації зерна (~25%)", "3b. No grain emulation (~25%)",
            "Той самий розмір, що й у варіанті 3, але кодер не намагається зберегти шум: картинка чистіша й чіткіша, але «пластиковіша».",
            "Same size as preset 3, but the encoder does not try to keep the noise: cleaner and sharper picture, but more \"plastic\"."),
        ["cpu4"] = new("4. Сильне стиснення, зерно збережене (~17%)", "4. Strong compression, grain kept (~17%)",
            "Помітні втрати на швидких прольотах. Для Telegram, коли розмір важливий.",
            "Visible losses on fast flybys. For Telegram when size matters."),
        ["cpu5"] = new("5. Прибрано шум, чистіша картинка (~15%)", "5. Denoised, cleaner picture (~15%)",
            "Фільтр прибирає аналоговий шум, тому файл значно менший. Картинка гладенька, трохи розмита.",
            "The filter removes analog noise, so the file is much smaller. The picture is smooth, slightly blurry."),
        ["cpu6"] = new("6. Мінімальний розмір, сильно розмито (~6%)", "6. Minimum size, heavily blurred (~6%)",
            "Найменший файл. Деталі змазані. Щоб просто показати політ.",
            "Smallest file. Details are smeared. Just to show the flight."),

        ["gpu1"] = new("1. Майже без втрат (~88%, 2 с)", "1. Nearly lossless (~88%, 2 s)",
            "Якість як в оригіналу, але файл майже не менший. Сенс лише перекодувати в H.265.",
            "Same quality as the original, but the file is hardly smaller. Only useful for converting to H.265."),
        ["gpu2"] = new("2. Висока якість (~53%, 2 с)", "2. High quality (~53%, 2 s)",
            "На око як оригінал. Приблизно як процесорний пресет 1, але в 10 разів швидше.",
            "Looks like the original. Roughly like CPU preset 1, but 10 times faster."),
        ["gpu3"] = new("3. Висока якість, адаптивний (~43%, повільно ~25 с)", "3. High quality, adaptive (~43%, slow ~25 s)",
            "Кодер сам розподіляє бітрейт. Повільно, бо вмикається аналіз кадрів. Виграшу майже немає.",
            "The encoder distributes the bitrate itself. Slow because frame analysis is enabled. Almost no gain."),
        ["gpu4"] = new("4. Прибрано шум + висока якість (~33%, 2 с)", "4. Denoised + high quality (~33%, 2 s)",
            "Слабкий шумодав, картинка чиста. Дуже гарне співвідношення якість/розмір.",
            "Weak denoise, clean picture. A very good quality/size ratio."),
        ["gpu5"] = new("5. Баланс — рекомендовано (~23%, 2 с)", "5. Balanced — recommended (~23%, 2 s)",
            "Найкращий компроміс: схоже на процесорний пресет 3, але миттєво.",
            "The best compromise: similar to CPU preset 3, but instant."),
        ["gpu6"] = new("6. Фіксований бітрейт 3 Мбіт/с (~22%, повільно ~20 с)", "6. Fixed bitrate 3 Mbit/s (~22%, slow ~20 s)",
            "Передбачуваний розмір файлу (~22 МБ за хвилину). Повільно через аналіз кадрів.",
            "Predictable file size (~22 MB per minute). Slow because of frame analysis."),
        ["gpu7"] = new("7. Сильний шумодав, малий файл (~12%, 2 с)", "7. Strong denoise, small file (~12%, 2 s)",
            "Для Telegram. Картинка гладенька, деталі розмиті.",
            "For Telegram. Smooth picture, blurred details."),
        ["gpu8"] = new("8. Фіксований бітрейт 1,5 Мбіт/с (~11%, повільно ~20 с)", "8. Fixed bitrate 1.5 Mbit/s (~11%, slow ~20 s)",
            "Близько 11 МБ за хвилину. Помітні артефакти.",
            "About 11 MB per minute. Visible artifacts."),
        ["gpu9"] = new("9. Мінімальний розмір (~8%, 2 с)", "9. Minimum size (~8%, 2 s)",
            "Найменший файл. Сильні артефакти (квадратики) на швидкому русі.",
            "Smallest file. Heavy artifacts (blocks) on fast motion."),
    };

    /// <summary>Maps a legacy (Ukrainian display name) preset value from old settings.json to a stable id.</summary>
    public static string? LegacyNameToId(string? name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        if (name == "Власний") return CustomId;
        foreach (var kv in Presets) if (kv.Value.NameUk == name) return kv.Key;
        return null;
    }
}
