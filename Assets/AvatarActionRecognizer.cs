using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Vista.Runtime
{
    /// Central recognizer used by BOTH text chat and voice input so the vocabulary
    /// stays in one place. Maps user phrases → Animator trigger names.
    ///
    /// NOTE: A trigger only actually plays if the Animator Controller on your
    /// avatar prefab has a matching parameter + state. Existing prefab already
    /// has: Wave, Dance, Jump, IsTalking. Others are ready in code — add
    /// the matching Animator states in Unity to enable them.
    public static class AvatarActionRecognizer
    {
        public readonly struct Action
        {
            public readonly string TriggerName;
            public readonly string DisplayName;
            public Action(string trigger, string display) { TriggerName = trigger; DisplayName = display; }
            public bool IsValid => !string.IsNullOrEmpty(TriggerName);
            public static readonly Action None = new Action(null, null);
        }

        // Ordered: longer / more specific phrases first so "backflip" wins over "flip".
        private static readonly List<(string[] keywords, Action action)> _map = new()
        {
            (new[] { "back flip", "backflip", "back-flip" },     new Action("Backflip", "backflip")),
            (new[] { "front flip", "frontflip" },                new Action("Frontflip", "frontflip")),
            (new[] { "cartwheel" },                              new Action("Cartwheel", "cartwheel")),
            (new[] { "roll", "barrel roll" },                    new Action("Roll",      "roll")),
            (new[] { "spin", "twirl", "pirouette" },             new Action("Spin",      "spin")),
            (new[] { "flip", "somersault" },                     new Action("Flip",      "flip")),
            (new[] { "dance", "boogie", "groove" },              new Action("Dance",     "dance")),
            (new[] { "wave", "hi ", "hello", "greet", "hey there" }, new Action("Wave",  "wave")),
            (new[] { "jump", "hop", "leap" },                    new Action("Jump",     "jump")),
            (new[] { "sit down", "sit " },                       new Action("Sit",      "sit")),
            (new[] { "stand up", "get up", "stand " },           new Action("Stand",    "stand")),
            (new[] { "clap", "applaud" },                        new Action("Clap",     "clap")),
            (new[] { "cheer", "hooray", "yay" },                 new Action("Cheer",    "cheer")),
            (new[] { "bow" },                                    new Action("Bow",      "bow")),
            (new[] { "laugh", "haha", "lol" },                   new Action("Laugh",    "laugh")),
            (new[] { "cry", "sob" },                             new Action("Cry",      "cry")),
            (new[] { "angry", "mad" },                           new Action("Angry",    "angry")),
            (new[] { "sleep", "tired", "yawn" },                 new Action("Sleep",    "sleep")),
            (new[] { "punch" },                                  new Action("Punch",    "punch")),
            (new[] { "kick" },                                   new Action("Kick",     "kick")),
            (new[] { "nod", "yes " },                            new Action("Nod",      "nod")),
            (new[] { "shake head", "no ", "nope" },              new Action("Shake",    "shake")),
            (new[] { "thumbs up", "thumbsup", "like it" },       new Action("ThumbsUp", "thumbs up")),
            (new[] { "point" },                                  new Action("Point",    "point")),
            (new[] { "salute" },                                 new Action("Salute",   "salute")),
            (new[] { "goodbye", "bye ", "farewell", "see ya", "see you" }, new Action("Wave", "wave goodbye")),
            (new[] { "thanks", "thank you" },                    new Action("Bow",      "thanks")),
        };

        public static Action Recognize(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return Action.None;
            string normalized = " " + Regex.Replace(input.ToLowerInvariant(), @"[^\p{L}\p{N}]+", " ").Trim() + " ";
            foreach (var (keywords, action) in _map)
            {
                foreach (string kw in keywords)
                {
                    if (normalized.Contains(" " + kw.Trim() + " "))
                        return action;
                }
            }
            return Action.None;
        }

        // Do not turn questions like "What is a wave?" into animation commands.
        static readonly Regex Command = new(
            @"^(?:(?:hey |hi )?vista )?(?:(?:can|could|would) you )?(?:please )?(?:do a |give me a )?" +
            @"(wave|dance|boogie|groove|jump|hop|leap|hi|hello|hey there|goodbye|bye)" +
            @"(?: for me| at me| to me| to us| there| vista)?(?: please)?$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static bool TryCommand(string input, out Action action)
        {
            string words = Regex.Replace(input ?? "", @"[^\p{L}\p{N}]+", " ").Trim();
            Match command = Command.Match(words);
            action = command.Success ? Recognize(command.Groups[1].Value) : Action.None;
            return action.IsValid;
        }

        /// Handy for populating a UI "try saying..." hint list.
        public static IEnumerable<string> AllDisplayNames()
        {
            var seen = new HashSet<string>();
            foreach (var (_, action) in _map)
                if (seen.Add(action.DisplayName)) yield return action.DisplayName;
        }
    }
}
