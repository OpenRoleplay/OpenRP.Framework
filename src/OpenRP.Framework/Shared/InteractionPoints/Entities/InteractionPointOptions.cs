using SampSharp.Entities.SAMP;
using System.Numerics;

namespace OpenRP.Framework.Shared.InteractionPoints.Entities
{
    /// <summary>
    /// Where an interaction point is and how it looks. A feature fills this in from its own data (a door row, a map
    /// object) every time that data loads or changes.
    /// </summary>
    public class InteractionPointOptions
    {
        public const int AnySpace = -1;
        public const float DefaultRange = 2.0f;
        public const float DefaultLabelDrawDistance = 10.0f;

        public Vector3 Position { get; init; }

        /// <summary>The interior the point is in, or <see cref="AnySpace"/> for every interior.</summary>
        public int Interior { get; init; } = AnySpace;

        /// <summary>The virtual world the point is in, or <see cref="AnySpace"/> for every virtual world.</summary>
        public int VirtualWorld { get; init; } = AnySpace;

        /// <summary>How close, in units, a player must stand to use the point.</summary>
        public float Range { get; init; } = DefaultRange;

        /// <summary>A short name of the point, for the label and for the choice when several points share a spot.</summary>
        public required string Prompt { get; init; }

        /// <summary>The command that does the same as pressing Y, for example "/atm".</summary>
        public required string CommandHint { get; init; }

        /// <summary>The whole label text; null shows the default "{Prompt}", then "Press Y or use {CommandHint}".</summary>
        public string? LabelText { get; init; }

        public bool ShowLabel { get; init; } = true;
        public Color LabelColor { get; init; } = Color.White;
        public float LabelDrawDistance { get; init; } = DefaultLabelDrawDistance;
        public bool LabelTestLos { get; init; }

        /// <summary>Where the label sits relative to <see cref="Position"/>, for example above an ATM.</summary>
        public Vector3 LabelOffset { get; init; } = Vector3.Zero;

        /// <summary>A pickup model that only marks the spot (walking into it does nothing), or null for none.</summary>
        public int? MarkerModel { get; init; }

        public string GetLabelText()
        {
            return LabelText ?? $"{Prompt}\nPress Y or use {CommandHint}";
        }
    }
}
