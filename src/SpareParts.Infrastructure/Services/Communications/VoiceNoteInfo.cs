namespace SpareParts.Infrastructure.Services;

/// <summary>What the chat shows for a voice note before it is played.</summary>
/// <param name="DurationSeconds">Length, rounded to whole seconds.</param>
/// <param name="Waveform">One digit per bar, 0 (quiet) to 9 (loud).</param>
public sealed record VoiceNoteInfo(int DurationSeconds, string Waveform);
