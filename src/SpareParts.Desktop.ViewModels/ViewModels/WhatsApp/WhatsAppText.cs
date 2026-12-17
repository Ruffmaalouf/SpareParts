using SpareParts.Domain.Communications;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>Turns what the API sends into what the chat shows. Same rules as the website's chat-text.js.</summary>
    public static class WhatsAppText
    {
        private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-GB");

        // The server stores a short label in front of anything that is not plain text.
        private static readonly (string Label, string Icon, string Name)[] Labels =
        [
            ("[Photo]", "camera", "Photo"),
            ("[Voice note]", "mic", "Voice note"),
            ("[Video]", "video", "Video"),
            ("[File]", "file", "File"),
            ("[Sticker]", "camera", "Sticker"),
            ("[Location]", "pin", "Location"),
            ("[Contact]", "user", "Contact")
        ];

        public static bool IsOutbound(CommunicationConversationMessageDto message) => message.Direction == "Outbound";

        /// <summary>The API's times are UTC but carry no mark that says so.</summary>
        public static DateTime ToLocal(DateTime value)
            => value.Kind == DateTimeKind.Local ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc).ToLocalTime();

        public static DateTime TimeOf(CommunicationConversationMessageDto message)
            => ToLocal(IsOutbound(message) ? message.SentAt ?? message.CreatedAt : message.CreatedAt);

        public static string Clock(DateTime time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);

        public static string DayLabel(DateTime time, DateTime now)
            => (now.Date - time.Date).Days switch
            {
                0 => "Today",
                1 => "Yesterday",
                -1 => "Tomorrow",
                _ => time.ToString(time.Year == now.Year ? "ddd d MMMM" : "ddd d MMMM yyyy", English)
            };

        public static string ListTime(DateTime time, DateTime now)
            => (now.Date - time.Date).Days switch
            {
                <= 0 => Clock(time),
                1 => "Yesterday",
                < 7 => time.ToString("dddd", English),
                _ => time.ToString(time.Year == now.Year ? "d MMM" : "d MMM yy", English)
            };

        public static string FormatPhone(string? phone)
        {
            var text = (phone ?? string.Empty).Trim();
            var lebanese = Regex.Match(text, @"^\+961(\d{1,2})(\d{3})(\d{3})$");
            return lebanese.Success
                ? $"+961 {lebanese.Groups[1].Value} {lebanese.Groups[2].Value} {lebanese.Groups[3].Value}"
                : text;
        }

        public static string Duration(double seconds)
        {
            var whole = (int)Math.Max(0, Math.Round(seconds));
            return $"{whole / 60}:{whole % 60:00}";
        }

        /// <summary>Null for someone who has no name yet: the avatar then shows a person instead of letters.</summary>
        public static string? Initials(string? name)
        {
            var text = (name ?? string.Empty).Trim();
            if (text.Length == 0 || Regex.IsMatch(text, @"^[+\d\s()-]+$"))
            {
                return null;
            }

            var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            var letters = words.Length > 1 ? Letters(words[0], 1) + Letters(words[1], 1) : Letters(words[0], 2);
            return letters.ToUpperInvariant();
        }

        public static string DisplayName(string? name, string phone)
        {
            var text = (name ?? string.Empty).Trim();
            return text.Length == 0 || text == phone ? FormatPhone(phone) : text;
        }

        public static WhatsAppPreview Preview(string? body)
        {
            var text = (body ?? string.Empty).Trim();
            foreach (var (label, icon, name) in Labels)
            {
                if (text.StartsWith(label, StringComparison.Ordinal))
                {
                    var words = text[label.Length..].Trim();
                    return new WhatsAppPreview(icon, words.Length == 0 ? name : words);
                }
            }

            return new WhatsAppPreview(null, text);
        }

        /// <summary>The words under a photo or beside a file, without the stored label.</summary>
        public static string Caption(CommunicationConversationMessageDto message)
        {
            var text = (message.Body ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(message.MediaType))
            {
                return text;
            }

            var label = Labels.Select(item => item.Label).FirstOrDefault(item => text.StartsWith(item, StringComparison.Ordinal));
            return label == null ? text : text[label.Length..].Trim();
        }

        /// <summary>True when the first letter is Arabic, so the line starts at the right.</summary>
        public static bool IsRightToLeft(string? text)
        {
            var letter = (text ?? string.Empty).FirstOrDefault(char.IsLetter);
            return letter is >= '֐' and <= 'ࣿ' or >= 'יִ' and <= 'ﻼ';
        }

        /// <summary>Why a message was not sent, ready to follow "Not sent: ".</summary>
        public static string FailureReason(string? message)
        {
            var text = (message ?? string.Empty).Trim().TrimEnd('.');
            if (text.Length == 0)
            {
                return "WhatsApp did not take it";
            }

            var startsLikeSentence = text.Length > 1 && char.IsAsciiLetterUpper(text[0]) && char.IsAsciiLetterLower(text[1]);
            return startsLikeSentence && !text.StartsWith("WhatsApp", StringComparison.Ordinal)
                ? char.ToLowerInvariant(text[0]) + text[1..]
                : text;
        }

        private static string Letters(string word, int count)
        {
            var letters = StringInfo.GetTextElementEnumerator(word);
            var picked = new List<string>();
            while (picked.Count < count && letters.MoveNext())
            {
                picked.Add(letters.GetTextElement());
            }

            return string.Concat(picked);
        }
    }
}
