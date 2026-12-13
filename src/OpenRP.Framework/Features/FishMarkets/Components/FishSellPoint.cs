using OpenRP.Framework.Database.Models;
using OpenRP.Framework.Shared.BaseManager.Entities;
using SampSharp.Entities;
using System.Numerics;

namespace OpenRP.Framework.Features.FishMarkets.Components
{
    /// <summary>
    /// A spot where players sell fish to its market, the parent entity. Its interaction point is on the same entity.
    /// </summary>
    public class FishSellPoint : Component, IBaseDataComponent, IChangeable, IDeletable
    {
        private readonly FishSellPointModel _pointModel;
        private bool _hasChanges;
        private bool _isDeleted;

        public FishSellPoint(FishSellPointModel pointModel)
        {
            _pointModel = pointModel;
        }

        public bool HasChanges()
        {
            return _hasChanges;
        }

        public void ProcessChanges(bool processChanges = true)
        {
            _hasChanges = processChanges;
        }

        public bool IsDeleted()
        {
            return _isDeleted;
        }

        public void ProcessDeletion(bool processDeletion = true)
        {
            _isDeleted = processDeletion;
        }

        public FishSellPointModel GetRawFishSellPointModel()
        {
            return _pointModel;
        }

        public ulong GetId()
        {
            return _pointModel.Id;
        }

        /// <summary>The market this point sells to, or null when it isn't loaded.</summary>
        public FishMarket? GetMarket()
        {
            return GetComponentInParent<FishMarket>();
        }

        public Vector3 GetPosition()
        {
            return new Vector3(_pointModel.X, _pointModel.Y, _pointModel.Z);
        }

        public int GetInterior()
        {
            return _pointModel.Interior;
        }

        /// <summary>The property whose virtual world the point is in, or null for outside.</summary>
        public ulong? GetInsidePropertyId()
        {
            return _pointModel.InsidePropertyId;
        }

        public float GetRange()
        {
            return _pointModel.Range;
        }

        /// <summary>Moves the point, in an interior and inside a property's virtual world or outside (null).</summary>
        public void SetPlace(Vector3 position, int interior, ulong? insidePropertyId)
        {
            _pointModel.X = position.X;
            _pointModel.Y = position.Y;
            _pointModel.Z = position.Z;
            _pointModel.Interior = interior;
            _pointModel.InsidePropertyId = insidePropertyId;
            ProcessChanges();
        }

        public void SetRange(float range)
        {
            _pointModel.Range = range;
            ProcessChanges();
        }
    }
}
