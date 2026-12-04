using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public class BaahSentence
{
    public const int DefaultMaxWordCount = 10;
    // Matches the max character length from PlayerMessage
    public const int DefaultMaxCharacterCount = 120;

    private readonly List<string> _entries = new List<string>();

    public int MaxWordCount { get; }
    public int MaxCharacterCount { get; }

    public IReadOnlyList<string> Entries => _entries;
    public int WordCount { get; private set; }
    public string Text { get; private set; } = string.Empty;

    public bool IsEmpty => _entries.Count == 0;
    // This only blocks words not punctuation because that would fill up the word count very fast
    public bool IsFull => WordCount >= MaxWordCount;

    public BaahSentence(int maxWordCount = DefaultMaxWordCount, int maxCharacterCount = DefaultMaxCharacterCount)
    {
        if (maxWordCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxWordCount), "Max word count must be at least 1.");
        }
        if (maxCharacterCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxCharacterCount), "Max character count must be at least 1.");
        }

        MaxWordCount = maxWordCount;
        MaxCharacterCount = maxCharacterCount;
    }

    public bool CanAddWord(string entry)
    {
        if (string.IsNullOrWhiteSpace(entry))
        {
            return false;
        }

        entry = entry.Trim();

        if (!IsPunctuation(entry) && IsFull)
        {
            return false;
        }

        // Check if adding this word would exceed the max character count
        return Build(_entries.Append(entry)).Length <= MaxCharacterCount;
    }

    public bool TryAddWord(string entry)
    {
        if (!CanAddWord(entry))
        {
            return false;
        }

        entry = entry.Trim();
        _entries.Add(entry);

        if (!IsPunctuation(entry))
        {
            WordCount++;
        }

        Text = Build(_entries);
        return true;
    }

    public bool UndoLastWord()
    {
        if (IsEmpty)
        {
            return false;
        }

        int lastIndex = _entries.Count - 1;

        if (!IsPunctuation(_entries[lastIndex]))
        {
            WordCount--;
        }

        _entries.RemoveAt(lastIndex);
        Text = Build(_entries);
        return true;
    }

    public void Clear()
    {
        _entries.Clear();
        WordCount = 0;
        Text = string.Empty;
    }

    public static bool IsPunctuation(string entry)
    {
        if (string.IsNullOrWhiteSpace(entry))
        {
            return false;
        }

        foreach (char character in entry.Trim())
        {
            if (!char.IsPunctuation(character))
            {
                return false;
            }
        }

        return true;
    }

    internal static string Build(IEnumerable<string> entries)
    {
        StringBuilder builder = new StringBuilder();
        bool capitalizeNext = true;

        foreach (string entry in entries)
        {
            if (IsPunctuation(entry))
            {
                // Punctuation doesn't get a space before it
                builder.Append(entry);

                // Next word should be capitalized if it ended the sentence
                if (EndsSentence(entry))
                {
                    capitalizeNext = true;
                }

                continue;
            }

            if (builder.Length > 0)
            {
                builder.Append(' ');
            }

            // Capitalizes the i if it's a standalone word
            string word = string.Equals(entry, "i", StringComparison.Ordinal) ? "I" : entry;

            if (capitalizeNext)
            {
                word = Capitalize(word);
                capitalizeNext = false;
            }

            builder.Append(word);
        }

        return builder.ToString();
    }

    private static bool EndsSentence(string punctuation)
    {
        char lastChar = punctuation[punctuation.Length - 1];
        return lastChar == '.' || lastChar == '!' || lastChar == '?';
    }

    private static string Capitalize(string word)
    {
        return char.ToUpperInvariant(word[0]) + word.Substring(1);
    }
}