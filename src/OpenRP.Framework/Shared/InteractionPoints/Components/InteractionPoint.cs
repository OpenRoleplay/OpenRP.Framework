using OpenRP.Framework.Shared.InteractionPoints.Entities;
using OpenRP.OpenMp.Streamer;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using System.Numerics;

namespace OpenRP.Framework.Shared.InteractionPoints.Components
{
    /// <summary>
    /// A spot where a player can do something, on the same entity as the feature's own component (a door, an ATM). It
    /// knows where it is and how near is near; what happens there belongs to the feature.
    /// </summary>
    public class InteractionPoint : Component
    {
        private readonly InteractionPointOptions _options;
        private DynamicTextLabel? _label;
        private DynamicPickup? _marker;

        public InteractionPoint(InteractionPointOptions options)
        {
            _options = options;
        }

        /// <summary>Where the point is, as the feature set it.</summary>
        public Vector3 GetPosition()
        {
            return _options.Position;
        }

        /// <summary>How near a player has to be to use the point.</summary>
        public float GetRange()
        {
            return _options.Range;
        }

        /// <summary>The point's short name, such as "ATM", shown when several points share a spot.</summary>
        public string GetPrompt()
        {
            return _options.Prompt;
        }

        /// <summary>How far the player is from the point, ignoring interior and virtual world.</summary>
        public float GetDistanceTo(Player player)
        {
            return Vector3.Distance(_options.Position, player.Position);
        }

        /// <summary>
        /// Whether the player can use the point: in its interior and virtual world (or any, when it's set to -1) and
        /// within its range.
        /// </summary>
        public bool IsPlayerInRange(Player player)
        {
            return IsComponentAlive
                && player.IsComponentAlive
                && IsInSameSpace(_options.Interior, player.Interior)
                && IsInSameSpace(_options.VirtualWorld, player.VirtualWorld)
                && GetDistanceTo(player) <= _options.Range;
        }

        /// <summary>Replaces the whole label text, for labels that show live information.</summary>
        public void SetLabelText(string text)
        {
            if (_label != null && _label.IsComponentAlive)
            {
                _label.Text = text;
            }
        }

        /// <summary>Keeps the label the service made, so it's destroyed with the point.</summary>
        public void SetLabel(DynamicTextLabel label)
        {
            _label = label;
        }

        /// <summary>Keeps the marker pickup the service made, so it's destroyed with the point.</summary>
        public void SetMarker(DynamicPickup marker)
        {
            _marker = marker;
        }

        /// <summary>
        /// The label and marker go with the point, so removing a point leaves the feature's other children (its
        /// object) alone.
        /// </summary>
        protected override void OnDestroyComponent()
        {
            DestroyIfAlive(_label);
            DestroyIfAlive(_marker);
        }

        private static void DestroyIfAlive(Component? component)
        {
            if (component != null && component.IsComponentAlive)
            {
                component.DestroyEntity();
            }
        }

        private static bool IsInSameSpace(int pointSpace, int playerSpace)
        {
            return pointSpace == InteractionPointOptions.AnySpace || pointSpace == playerSpace;
        }
    }
}
