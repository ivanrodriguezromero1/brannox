namespace Brannox.Core.Listening;

public sealed record UtteranceDetectionOptions(
    double MinSpeechThreshold = 0.01,
    double MaxSpeechThreshold = 0.03,
    double NoiseMultiplier = 3,
    double NoiseAdaptation = 0.05,
    int PreRollMilliseconds = 500,
    int EndSilenceMilliseconds = 1000,
    int MinVoicedMilliseconds = 250,
    int MaxUtteranceMilliseconds = 15000);
