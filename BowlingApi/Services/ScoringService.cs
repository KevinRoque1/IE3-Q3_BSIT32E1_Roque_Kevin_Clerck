namespace BowlingApi.Services;

public interface IScoringService
{
    /// Validates the ScoreText of ONE frame and returns the pins knocked down per roll.
    /// Throws BadRequestException when the text breaks the bowling rules.
    IReadOnlyList<int> ParseFrame(string scoreText, int frameNumber);

    /// Total score for a player. scoreTexts = F1, F2, ... in order (only the frames played so far).
    int CalculateTotal(IReadOnlyList<string> scoreTexts);
}

public class ScoringService : IScoringService
{
    public IReadOnlyList<int> ParseFrame(string scoreText, int frameNumber)
    {
        if (frameNumber is < 1 or > 10) throw new BadRequestException("Frame must be F1..F10.");
        if (string.IsNullOrWhiteSpace(scoreText)) throw new BadRequestException("scoreText is required.");

        bool isTenth = frameNumber == 10;
        string[] tokens = scoreText.Split(' ');           // "7  3" -> an empty token -> rejected below
        if (tokens.Length > (isTenth ? 3 : 2))
            throw new BadRequestException($"Too many rolls for F{frameNumber}.");

        var rolls = new List<int>();
        int standing = 10;   // pins standing right now
        int rollInRack = 1;  // 1 = first roll at a full rack, 2 = second roll at the same rack

        for (int i = 0; i < tokens.Length; i++)
        {
            string t = tokens[i];
            // The UI writes "X 5 5" / "X 0 X" for the 10th-frame bonus rolls after a strike.
            bool bonusAfterStrike = isTenth && i == 2 && rolls[0] == 10;
            int value;

            if (t == "X")
            {
                if (standing != 10 || (rollInRack != 1 && !bonusAfterStrike))
                    throw new BadRequestException($"'X' is not possible on roll {i + 1}.");
                value = 10;
            }
            else if (t == "/")
            {
                if (rollInRack != 2) throw new BadRequestException("'/' is only valid on the second roll of a rack.");
                value = standing;
            }
            else if (t.Length == 1 && t[0] is >= '0' and <= '9')
            {
                value = t[0] - '0';
                if (value > standing)
                    throw new BadRequestException($"Roll {i + 1} knocks {value} pins but only {standing} are standing.");
                if (rollInRack == 2 && value == standing && !bonusAfterStrike)
                    throw new BadRequestException("Knocking all remaining pins must be written as '/'.");
            }
            else throw new BadRequestException($"Invalid roll '{t}'. Use X, /, or 0-9 separated by single spaces.");

            rolls.Add(value);
            standing -= value;
            if (standing == 0) { standing = 10; rollInRack = 1; } else rollInRack++;
        }

        // Completeness: an incomplete turn must never be POSTed.
        if (!isTenth)
        {
            int expected = rolls[0] == 10 ? 1 : 2;
            if (rolls.Count != expected)
                throw new BadRequestException(expected == 1
                    ? "A strike frame has exactly one roll: 'X'."
                    : $"F{frameNumber} needs two rolls.");
        }
        else
        {
            if (rolls.Count < 2) throw new BadRequestException("F10 needs at least 2 rolls.");
            int expected = (rolls[0] == 10 || rolls[0] + rolls[1] == 10) ? 3 : 2;
            if (rolls.Count != expected)
                throw new BadRequestException(expected == 3
                    ? "F10 with a strike or spare needs exactly 3 rolls."
                    : "F10 with an open frame has exactly 2 rolls.");
        }
        return rolls;
    }

    public int CalculateTotal(IReadOnlyList<string> scoreTexts)
    {
        var rolls = new List<int>();
        for (int i = 0; i < scoreTexts.Count; i++)
            rolls.AddRange(ParseFrame(scoreTexts[i], i + 1));

        int total = 0, idx = 0;
        for (int frame = 1; frame <= 9; frame++)
        {
            if (idx >= rolls.Count) return total;

            if (rolls[idx] == 10)                                   // strike: 10 + next two rolls
            {
                if (idx + 2 >= rolls.Count) return total;           // bonus rolls not thrown yet
                total += 10 + rolls[idx + 1] + rolls[idx + 2];
                idx += 1;
            }
            else
            {
                if (idx + 1 >= rolls.Count) return total;
                if (rolls[idx] + rolls[idx + 1] == 10)              // spare: 10 + next roll
                {
                    if (idx + 2 >= rolls.Count) return total;
                    total += 10 + rolls[idx + 2];
                }
                else total += rolls[idx] + rolls[idx + 1];          // open: just the pins
                idx += 2;
            }
        }
        // frame 10 is only in `rolls` once it was complete -> its score is the sum of its rolls
        return total + rolls.Skip(idx).Sum();
    }
}