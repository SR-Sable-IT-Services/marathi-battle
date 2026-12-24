using System.Collections.Generic;

namespace GanimiKava.Gameplay
{
    /// <summary>Which order each placed squad is following, and which squad the next order goes to.</summary>
    public sealed class SquadOrders
    {
        private readonly List<SquadOrder> orders = new List<SquadOrder>();
        private SquadOrder common = SquadOrder.Hold;

        /// <summary>-1 means every squad.</summary>
        public int Selected { get; private set; } = -1;
        public int Count => orders.Count;

        public int Add()
        {
            orders.Add(common);
            return orders.Count - 1;
        }

        public SquadOrder Of(int squad) => orders[squad];

        /// <summary>All, then each squad in turn. Choosing does nothing with fewer than two squads.</summary>
        public void SelectNext() => Selected = orders.Count < 2 || Selected >= orders.Count - 1 ? -1 : Selected + 1;

        public void Give(SquadOrder order)
        {
            if (Selected >= 0)
            {
                orders[Selected] = order;
                return;
            }
            common = order;
            for (var i = 0; i < orders.Count; i++) orders[i] = order;
        }

        /// <summary>Changes every squad following one order, whatever is selected.</summary>
        public void Replace(SquadOrder from, SquadOrder to)
        {
            if (common == from) common = to;
            for (var i = 0; i < orders.Count; i++)
                if (orders[i] == from) orders[i] = to;
        }

        /// <summary>True once everyone has been told to leave.</summary>
        public bool AllRetreating =>
            orders.Count == 0 ? common == SquadOrder.Retreat : !orders.Exists(o => o != SquadOrder.Retreat);
    }
}
