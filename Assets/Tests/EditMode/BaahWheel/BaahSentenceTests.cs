using System;
using NUnit.Framework;

[Category("Baah Wheel")]
public class BaahSentenceTests
{
    private BaahSentence _sentence;

    [SetUp]
    public void SetUp()
    {
        _sentence = new BaahSentence();
    }

    private static void AddAll(BaahSentence sentence, params string[] entries)
    {
        foreach (string entry in entries)
            Assert.That(sentence.TryAddWord(entry), Is.True, $"Could not add '{entry}'.");
    }

    [Test]
    public void New_IsEmpty()
    {
        Assert.That(_sentence.IsEmpty, Is.True);
        Assert.That(_sentence.Text, Is.Empty);
        Assert.That(_sentence.WordCount, Is.EqualTo(0));
        Assert.That(_sentence.MaxWordCount, Is.EqualTo(BaahSentence.DefaultMaxWordCount));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void New_InvalidMaxWordCount_Throws(int maxWordCount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BaahSentence(maxWordCount));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void New_InvalidMaxCharacterCount_Throws(int maxCharacterCount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BaahSentence(10, maxCharacterCount));
    }

    [Test]
    public void TryAddWord_FirstWord_IsCapitalized()
    {
        AddAll(_sentence, "barn");

        Assert.That(_sentence.Text, Is.EqualTo("Barn"));
    }

    [Test]
    public void TryAddWord_MultipleWords_SeparatedBySingleSpaces()
    {
        AddAll(_sentence, "follow", "me");

        Assert.That(_sentence.Text, Is.EqualTo("Follow me"));
    }

    [Test]
    public void TryAddWord_Punctuation_HasNoSpaceBefore()
    {
        AddAll(_sentence, "wait", ",", "follow", "me", ".");

        Assert.That(_sentence.Text, Is.EqualTo("Wait, follow me."));
    }

    [TestCase(".")]
    [TestCase("!")]
    [TestCase("?")]
    public void TryAddWord_WordAfterSentenceEnd_IsCapitalized(string punctuation)
    {
        AddAll(_sentence, "wow", punctuation, "follow", "me");

        Assert.That(_sentence.Text, Is.EqualTo($"Wow{punctuation} Follow me"));
    }

    [Test]
    public void TryAddWord_WordAfterComma_IsNotCapitalized()
    {
        AddAll(_sentence, "wait", ",", "run");

        Assert.That(_sentence.Text, Is.EqualTo("Wait, run"));
    }

    [Test]
    public void TryAddWord_StandaloneI_IsAlwaysUppercase()
    {
        AddAll(_sentence, "you", "and", "i");

        Assert.That(_sentence.Text, Is.EqualTo("You and I"));
    }

    [Test]
    public void TryAddWord_WordsContainingI_AreNotChanged()
    {
        AddAll(_sentence, "red", "is", "innocent");

        Assert.That(_sentence.Text, Is.EqualTo("Red is innocent"));
    }

    [Test]
    public void TryAddWord_TrimsWhitespace()
    {
        AddAll(_sentence, "  barn  ", " ! ");

        Assert.That(_sentence.Text, Is.EqualTo("Barn!"));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void TryAddWord_EmptyEntry_ReturnsFalse(string entry)
    {
        Assert.That(_sentence.TryAddWord(entry), Is.False);
        Assert.That(_sentence.IsEmpty, Is.True);
    }

    [Test]
    public void TryAddWord_WordOverMaxWordCount_ReturnsFalseAndKeepsText()
    {
        BaahSentence sentence = new BaahSentence(maxWordCount: 2);
        AddAll(sentence, "follow", "me");

        bool added = sentence.TryAddWord("now");

        Assert.That(added, Is.False);
        Assert.That(sentence.IsFull, Is.True);
        Assert.That(sentence.Text, Is.EqualTo("Follow me"));
    }

    [Test]
    public void TryAddWord_DefaultMax_AllowsExactlyTenWords()
    {
        for (int i = 0; i < BaahSentence.DefaultMaxWordCount; i++)
            Assert.That(_sentence.TryAddWord("baah"), Is.True, $"Word {i + 1} was rejected.");

        Assert.That(_sentence.WordCount, Is.EqualTo(10));
        Assert.That(_sentence.TryAddWord("baah"), Is.False);
    }

    [Test]
    public void TryAddWord_Punctuation_DoesNotCountAsWord()
    {
        AddAll(_sentence, "wow", "!", "?");

        Assert.That(_sentence.WordCount, Is.EqualTo(1));
    }

    [Test]
    public void TryAddWord_PunctuationWhenFull_IsStillAllowed()
    {
        BaahSentence sentence = new BaahSentence(maxWordCount: 1);
        AddAll(sentence, "help");

        Assert.That(sentence.TryAddWord("!"), Is.True);
        Assert.That(sentence.Text, Is.EqualTo("Help!"));
    }

    [Test]
    public void TryAddWord_MultiWordEntry_CountsAsOneWord()
    {
        AddAll(_sentence, "chicken coop");

        Assert.That(_sentence.WordCount, Is.EqualTo(1));
    }

    [Test]
    public void TryAddWord_EntryThatExceedsCharacterLimit_ReturnsFalse()
    {
        BaahSentence sentence = new BaahSentence(maxWordCount: 10, maxCharacterCount: 10);
        AddAll(sentence, "barn"); // "Barn" = 4

        bool added = sentence.TryAddWord("pasture"); // "Barn pasture" = 12

        Assert.That(added, Is.False);
        Assert.That(sentence.Text, Is.EqualTo("Barn"));
    }

    [Test]
    public void TryAddWord_EntryThatExactlyReachesCharacterLimit_IsAllowed()
    {
        BaahSentence sentence = new BaahSentence(maxWordCount: 10, maxCharacterCount: 8);
        AddAll(sentence, "barn"); // "Barn" = 4

        Assert.That(sentence.TryAddWord("pon"), Is.True); // "Barn pon" = 8
    }

    [Test]
    public void CanAddWord_DoesNotChangeSentence()
    {
        AddAll(_sentence, "barn");

        _sentence.CanAddWord("pond");

        Assert.That(_sentence.Text, Is.EqualTo("Barn"));
        Assert.That(_sentence.Entries.Count, Is.EqualTo(1));
    }

    // --- UndoLastWord / Clear ---

    [Test]
    public void UndoLastWord_RemovesLastEntry()
    {
        AddAll(_sentence, "follow", "me");

        Assert.That(_sentence.UndoLastWord(), Is.True);
        Assert.That(_sentence.Text, Is.EqualTo("Follow"));
        Assert.That(_sentence.WordCount, Is.EqualTo(1));
    }

    [Test]
    public void UndoLastWord_Punctuation_KeepsWordCount()
    {
        AddAll(_sentence, "wow", "!");

        _sentence.UndoLastWord();

        Assert.That(_sentence.Text, Is.EqualTo("Wow"));
        Assert.That(_sentence.WordCount, Is.EqualTo(1));
    }

    [Test]
    public void UndoLastWord_WhenFull_AllowsNewWord()
    {
        BaahSentence sentence = new BaahSentence(maxWordCount: 1);
        AddAll(sentence, "barn");

        sentence.UndoLastWord();

        Assert.That(sentence.TryAddWord("pond"), Is.True);
        Assert.That(sentence.Text, Is.EqualTo("Pond"));
    }

    [Test]
    public void UndoLastWord_RebuildsCapitalization()
    {
        AddAll(_sentence, "wow", "!", "run");

        _sentence.UndoLastWord(); // removes "run"
        _sentence.UndoLastWord(); // removes "!"
        _sentence.TryAddWord("run");

        Assert.That(_sentence.Text, Is.EqualTo("Wow run"));
    }

    [Test]
    public void UndoLastWord_WhenEmpty_ReturnsFalse()
    {
        Assert.That(_sentence.UndoLastWord(), Is.False);
    }

    [Test]
    public void Clear_ResetsEverything()
    {
        AddAll(_sentence, "follow", "me", "!");

        _sentence.Clear();

        Assert.That(_sentence.IsEmpty, Is.True);
        Assert.That(_sentence.Text, Is.Empty);
        Assert.That(_sentence.WordCount, Is.EqualTo(0));
    }

    [TestCase("!", ExpectedResult = true)]
    [TestCase("?", ExpectedResult = true)]
    [TestCase(".", ExpectedResult = true)]
    [TestCase(",", ExpectedResult = true)]
    [TestCase("?!", ExpectedResult = true)]
    [TestCase(" ! ", ExpectedResult = true)]
    [TestCase("barn", ExpectedResult = false)]
    [TestCase("trust me", ExpectedResult = false)]
    [TestCase("", ExpectedResult = false)]
    [TestCase(null, ExpectedResult = false)]
    public bool IsPunctuation_DetectsPunctuationOnlyEntries(string entry)
    {
        return BaahSentence.IsPunctuation(entry);
    }
}