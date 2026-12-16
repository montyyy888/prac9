using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Practice07
{
    internal class Program
    {
        static char delimiter = ';';
        static bool quiet;
        static string lastError = "";
        static int lastCategory;
        static string[] categoryNames = { "бракує або зайві поля", "не той тип", "значення поза межами" };

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            string dir = AppContext.BaseDirectory;
            string marks = Path.Combine(dir, "marks.txt");

            Console.WriteLine("Завдання 1. TrySplitFields");
            string[] samples =
            {
                "Коваль Олена;3;28.10.2025;4",
                " Бойко Тарас ; 4 ; 02.11.2025 ; 5 ",
                "Пилипчинець Марта;3;29.10.2025",
                "Шевчук Ніна;5;02.11.2025;4;зайве"
            };
            foreach (string s in samples)
            {
                bool ok = TrySplitFields(s, 4, out string[] f);
                Console.WriteLine($"  [{s}] -> {ok}" + (ok ? ", поля: " + string.Join(" | ", f) : ""));
            }

            Console.WriteLine();
            Console.WriteLine("Завдання 2. TryParseAmount");
            foreach (string s in new[] { "1250.00", "1250,00", "-15,50", "abc", "" })
            {
                bool ok = TryParseAmount(s, out decimal amount);
                Console.WriteLine($"  «{s}» -> {ok}, сума {amount}");
            }
            Console.WriteLine($"  0.1 + 0.2 == 0.3: double {0.1 + 0.2 == 0.3}, decimal {0.1m + 0.2m == 0.3m}");

            Console.WriteLine();
            Console.WriteLine("Завдання 3. ValidateDate");
            foreach (string s in new[] { "28.10.2025", "30.02.2025", "15.05.2030", "31.12.2019", "01.01.2020", "28-10-2025" })
            {
                bool ok = ValidateDate(s, out DateTime date);
                Console.WriteLine($"  «{s}» -> {ok}" + (ok ? $", {date:dd.MM.yyyy}" : ""));
            }

            Console.WriteLine();
            Console.WriteLine("Завдання 4. ReportErrors");
            ReportErrors(marks);

            Console.WriteLine();
            Console.WriteLine("Таблиця тестування");
            TestCases();

            Console.WriteLine();
            Console.WriteLine("Завдання 5. Прийом показників лічильників");
            Console.WriteLine("Файл meters.txt:");
            ProcessMeters(Path.Combine(dir, "meters.txt"), Path.Combine(dir, "meters_errors.txt"));
            Console.WriteLine("Файл meters_bad.txt (немає коректних записів):");
            ProcessMeters(Path.Combine(dir, "meters_bad.txt"), Path.Combine(dir, "meters_bad_errors.txt"));

            Console.WriteLine();
            Console.WriteLine("Самостійне 1. Два формати дати");
            foreach (string s in new[] { "28.10.2025", "2025-10-28", "2025/10/28" })
            {
                bool ok = ValidateDateMulti(s, out DateTime date);
                Console.WriteLine($"  «{s}» -> {ok}" + (ok ? $", {date:dd.MM.yyyy}" : ""));
            }

            Console.WriteLine();
            Console.WriteLine("Самостійне 2. CountByReason");
            CountByReason(marks);

            Console.WriteLine();
            Console.WriteLine("Самостійне 3. Визначення роздільника");
            ReportErrorsAuto(Path.Combine(dir, "marks_tab.txt"));
            char wrong = DetectDelimiter("вул. Шевченка, 5, кв. 3, під'їзд 2;12345678;01.11.2025");
            Console.WriteLine($"Хибний вибір: для рядка з адресою через коми визначено «{Describe(wrong)}», хоча роздільник ;");
        }

        // Повідомляє про помилку, запам'ятовує причину й категорію, завжди повертає false
        static bool Fail(int category, string message)
        {
            lastError = message;
            lastCategory = category;
            if (!quiet) Console.WriteLine("  " + message);
            return false;
        }

        // Розбиває рядок за роздільником, обрізає пробіли й перевіряє кількість полів
        static bool TrySplitFields(string line, int expected, out string[] fields)
        {
            fields = line.Split(delimiter);
            for (int i = 0; i < fields.Length; i++)
            {
                fields[i] = fields[i].Trim();
            }
            if (fields.Length != expected)
                return Fail(0, $"кількість полів: очікувалося {expected}, отримано {fields.Length}");
            return true;
        }

        // Розпізнає суму з крапкою або комою й відкидає від'ємні значення
        static bool TryParseAmount(string text, out decimal amount)
        {
            string normalized = text.Trim().Replace(',', '.');
            NumberStyles style = NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign;
            if (!decimal.TryParse(normalized, style, CultureInfo.InvariantCulture, out amount))
            {
                amount = 0;
                return Fail(1, $"«{text}» не є сумою");
            }
            if (amount < 0)
            {
                amount = 0;
                return Fail(2, $"сума {text} від'ємна");
            }
            return true;
        }

        // Перевіряє формат dd.MM.yyyy, існування дати та її межі
        static bool ValidateDate(string text, out DateTime date)
        {
            date = DateTime.MinValue;
            if (!Regex.IsMatch(text, @"^\d{2}\.\d{2}\.\d{4}$"))
                return Fail(1, $"«{text}» не відповідає формату dd.MM.yyyy");
            if (!DateTime.TryParseExact(text, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
                return Fail(2, $"дати {text} не існує");
            return CheckDateRange(date);
        }

        // Відкидає дати в майбутньому та старші за 2020 рік
        static bool CheckDateRange(DateTime date)
        {
            if (date > DateTime.Today)
                return Fail(2, $"дата {date:dd.MM.yyyy} ще не настала");
            if (date.Year < 2020)
                return Fail(2, $"дата {date:dd.MM.yyyy} старша за 2020 рік");
            return true;
        }

        static bool TryInt(string text, out int value)
        {
            return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        // Повна перевірка запису журналу: прізвище;номер роботи;дата;оцінка
        static bool CheckMarkLine(string line, out string name, out int mark)
        {
            name = "";
            mark = 0;
            if (!TrySplitFields(line, 4, out string[] f)) return false;
            if (f[0].Length == 0) return Fail(2, "прізвище не вказане");
            if (!TryInt(f[1], out int work)) return Fail(1, $"«{f[1]}» не є номером роботи");
            if (work < 1 || work > 17) return Fail(2, $"номер роботи {work} поза межами 1–17");
            if (!ValidateDate(f[2], out DateTime date)) return false;
            if (!TryInt(f[3], out int value)) return Fail(1, $"оцінка «{f[3]}» не є числом");
            if (value < 0 || value > 5) return Fail(2, $"оцінка {value} поза межами 0–5");
            name = f[0];
            mark = value;
            return true;
        }

        static string Shorten(string text)
        {
            return text.Length <= 40 ? text : text.Substring(0, 37) + "...";
        }

        // Читає файл і виводить таблицю битих рядків та підсумкові лічильники
        static void ReportErrors(string path)
        {
            if (!File.Exists(path))
            {
                Console.WriteLine($"Файл {Path.GetFileName(path)} не знайдено.");
                return;
            }
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            List<int> numbers = new List<int>();
            List<string> texts = new List<string>();
            List<string> reasons = new List<string>();
            int accepted = 0;
            int sum = 0;
            quiet = true;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0) continue;
                if (CheckMarkLine(lines[i], out string name, out int mark))
                {
                    accepted++;
                    sum += mark;
                }
                else
                {
                    numbers.Add(i + 1);
                    texts.Add(lines[i]);
                    reasons.Add(lastError);
                }
            }
            quiet = false;

            Console.WriteLine($"{"Рядок",-7}{"Текст",-42}Причина");
            for (int i = 0; i < numbers.Count; i++)
            {
                Console.WriteLine($"{numbers[i],-7}{Shorten(texts[i]),-42}{reasons[i]}");
            }
            Console.WriteLine($"Прочитано {accepted + numbers.Count}, прийнято {accepted}, відкинуто {numbers.Count}.");
            if (accepted > 0)
                Console.WriteLine($"Середній бал: {(double)sum / accepted:F2}");
        }

        static string Classify(string line)
        {
            if (line.Trim().Length == 0) return "пропущено (порожній рядок)";
            quiet = true;
            bool ok = CheckMarkLine(line, out string name, out int mark);
            quiet = false;
            return ok ? "прийнято" : "відхилено: " + lastError;
        }

        // Прогон шести типових випадків через перевірку запису
        static void TestCases()
        {
            string[] labels = { "коректний рядок", "бракує поля", "зайве поле", "не той тип", "значення поза межами", "порожній рядок" };
            string[] lines =
            {
                "Коваль Олена;3;28.10.2025;4",
                "Пилипчинець Марта;3;29.10.2025",
                "Шевчук Ніна;5;02.11.2025;4;зайве",
                "Гаврош Іван;3;29.10.2025;відм.",
                "Левдар Софія;3;29.10.2025;7",
                ""
            };
            string[] expected = { "прийнято", "відхилено", "відхилено", "відхилено", "відхилено", "пропущено" };
            for (int i = 0; i < labels.Length; i++)
            {
                Console.WriteLine($"  {labels[i]}: очікувано {expected[i]}; фактично {Classify(lines[i])}");
            }
        }

        static bool AllDigits(string text)
        {
            foreach (char c in text)
            {
                if (c < '0' || c > '9') return false;
            }
            return true;
        }

        // Повна перевірка запису лічильника: рахунок;адреса;дата;попередній;поточний
        static bool CheckMeterLine(string line, out string account, out string address, out DateTime date, out int previous, out int current)
        {
            account = "";
            address = "";
            date = DateTime.MinValue;
            previous = 0;
            current = 0;
            if (!TrySplitFields(line, 5, out string[] f)) return false;
            if (f[0].Length != 8 || !AllDigits(f[0])) return Fail(1, $"рахунок «{f[0]}» має складатися з 8 цифр");
            if (f[1].Length == 0) return Fail(2, "адреса не вказана");
            if (!ValidateDate(f[2], out date)) return false;
            if (!TryInt(f[3], out int prev)) return Fail(1, $"попередній показник «{f[3]}» не є цілим числом");
            if (!TryInt(f[4], out int curr)) return Fail(1, $"поточний показник «{f[4]}» не є цілим числом");
            if (prev < 0) return Fail(2, $"попередній показник {prev} від'ємний");
            if (curr < 0) return Fail(2, $"поточний показник {curr} від'ємний");
            if (curr < prev) return Fail(2, $"поточний показник {curr} менший за попередній {prev}");
            account = f[0];
            address = f[1];
            previous = prev;
            current = curr;
            return true;
        }

        // Приймає показники лічильників, биті записи пише у файл помилок, виводить підсумки
        static void ProcessMeters(string path, string errorsPath)
        {
            if (!File.Exists(path))
            {
                Console.WriteLine($"  Файл {Path.GetFileName(path)} не знайдено.");
                return;
            }
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            string[] accounts = new string[lines.Length];
            string[] addresses = new string[lines.Length];
            DateTime[] dates = new DateTime[lines.Length];
            int[] previous = new int[lines.Length];
            int[] current = new int[lines.Length];
            int count = 0;
            List<string> errors = new List<string>();
            quiet = true;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0) continue;
                if (CheckMeterLine(lines[i], out string account, out string address, out DateTime date, out int prev, out int curr))
                {
                    accounts[count] = account;
                    addresses[count] = address;
                    dates[count] = date;
                    previous[count] = prev;
                    current[count] = curr;
                    count++;
                }
                else
                {
                    errors.Add($"Рядок {i + 1}: {lines[i]} | причина: {lastError}");
                }
            }
            quiet = false;
            File.WriteAllLines(errorsPath, errors, Encoding.UTF8);

            Console.WriteLine($"  Прийнято: {count}, відхилено: {errors.Count}");
            Console.WriteLine($"  Помилки записано у {Path.GetFileName(errorsPath)}");
            if (count == 0)
            {
                Console.WriteLine("  Прийнятих записів немає, підсумки не обчислюються.");
                return;
            }
            int total = 0;
            int best = 0;
            int bestIndex = 0;
            for (int i = 0; i < count; i++)
            {
                int usage = current[i] - previous[i];
                total += usage;
                if (usage > best)
                {
                    best = usage;
                    bestIndex = i;
                }
            }
            Console.WriteLine($"  Загальна витрата: {total}");
            Console.WriteLine($"  Найбільша витрата: {best} ({addresses[bestIndex]}, рахунок {accounts[bestIndex]})");
        }

        // Те саме, що ValidateDate, але приймає dd.MM.yyyy і yyyy-MM-dd
        static bool ValidateDateMulti(string text, out DateTime date)
        {
            string[] formats = { "dd.MM.yyyy", "yyyy-MM-dd" };
            if (!DateTime.TryParseExact(text, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
                return Fail(1, $"«{text}» не відповідає жодному з форматів dd.MM.yyyy, yyyy-MM-dd");
            return CheckDateRange(date);
        }

        // Рахує відхилені рядки за причинами й виводить таблицю з відсотками
        static void CountByReason(string path)
        {
            if (!File.Exists(path))
            {
                Console.WriteLine($"Файл {Path.GetFileName(path)} не знайдено.");
                return;
            }
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            int[] counts = new int[categoryNames.Length];
            int rejected = 0;
            quiet = true;
            foreach (string line in lines)
            {
                if (line.Trim().Length == 0) continue;
                if (!CheckMarkLine(line, out string name, out int mark))
                {
                    counts[lastCategory]++;
                    rejected++;
                }
            }
            quiet = false;
            if (rejected == 0)
            {
                Console.WriteLine("Відхилених рядків немає.");
                return;
            }
            Console.WriteLine($"{"Причина",-26}{"Кількість",-11}Відсоток");
            for (int i = 0; i < counts.Length; i++)
            {
                Console.WriteLine($"{categoryNames[i],-26}{counts[i],-11}{counts[i] * 100.0 / rejected:F1}%");
            }
            Console.WriteLine($"{"Разом",-26}{rejected,-11}100.0%");
        }

        static string Describe(char c)
        {
            return c == '\t' ? "табуляція" : c == ',' ? "кома" : "крапка з комою";
        }

        // Обирає роздільник, якого найбільше в першому рядку
        static char DetectDelimiter(string firstLine)
        {
            char[] candidates = { ';', ',', '\t' };
            char best = ';';
            int bestCount = 0;
            foreach (char c in candidates)
            {
                int n = 0;
                foreach (char x in firstLine)
                {
                    if (x == c) n++;
                }
                if (n > bestCount)
                {
                    bestCount = n;
                    best = c;
                }
            }
            return best;
        }

        // Визначає роздільник за першим рядком файлу й запускає звіт про помилки
        static void ReportErrorsAuto(string path)
        {
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            if (lines.Length == 0)
            {
                Console.WriteLine("Файл порожній.");
                return;
            }
            delimiter = DetectDelimiter(lines[0]);
            Console.WriteLine($"Визначений роздільник: {Describe(delimiter)}");
            ReportErrors(path);
            delimiter = ';';
        }
    }
}