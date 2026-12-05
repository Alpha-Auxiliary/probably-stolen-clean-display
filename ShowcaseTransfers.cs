using System;
using System.Collections.Generic;

namespace CleanDisplay
{
    static class ShowcaseTransfers
    {
        internal sealed class Move
        {
            internal readonly GameItem Item;
            internal readonly GameGridInventory Destination;
            internal readonly GridShape Placement;

            internal Move(GameItem item,GameGridInventory destination,GridShape placement=null)
            {
                Item=item;
                Destination=destination;
                Placement=placement;
            }
        }

        internal static bool IsPinnedForTransfer(GameItem item)=>ItemPinHelper.IsPinned(item) ||
            GraphUtils.FindChildType<GameItem>(item,ItemPinHelper.IsPinned,null)!=null;

        internal static IEnumerable<GridShape> CandidateShapes(GridShape shape,GridShape inventory)
        {
            var candidate=new GridShapeBuilder(shape);
            for(int flip=0;flip<2;flip++) for(int turn=0;turn<4;turn++)
            {
                candidate.SetTransform(0,0,flip!=0,turn);
                for(int y=0;y+candidate.globalHeight<=inventory.globalHeight;y++)
                for(int x=0;x+candidate.globalWidth<=inventory.globalWidth;x++)
                {
                    candidate.SetPosition(inventory.minX+x,inventory.minY+y);
                    yield return candidate;
                }
            }
        }

        static SlotMarker WholeSlot(GameInventory inventory,GameItem item,GridShape shape)
        {
            var slot=inventory.TryInventorySlot(item,shape,null);
            return slot!=null && slot.inventory==inventory && slot.targetItem==null &&
                slot.numTransfer>=item.unitCount?slot:null;
        }

        static SlotMarker FindSlot(Move move)
        {
            var item=move.Item;
            if(item.parentInventory==null || IsPinnedForTransfer(item) || !item.MayRemove() || item.unitCount<=0 ||
                item.MaxNumRemove()<item.unitCount || !GeneralHelper.MayPlayerInsertInto(move.Destination)) return null;
            if(move.Placement!=null) return WholeSlot(move.Destination,item,move.Placement);
            foreach(var shape in CandidateShapes(item.modifiedShape,move.Destination.inventoryShape))
            {
                var slot=WholeSlot(move.Destination,item,shape);
                if(slot!=null) return slot;
            }
            return null;
        }

        // Each transfer uses the same slot operation as a manual move. Reverse completed transfers
        // if the two inventories have no legal next move or the game rejects a transfer.
        internal static bool TryApply(List<Move> pending,out bool restored)
        {
            restored=true;
            var history=new List<(GameItem item,GameInventory source,GridShape shape)>();
            try
            {
                while(pending.Count>0)
                {
                    int index=0;
                    SlotMarker slot=null;
                    for(;index<pending.Count;index++)
                    {
                        slot=FindSlot(pending[index]);
                        if(slot!=null) break;
                    }
                    if(slot==null) break;

                    var move=pending[index];
                    var item=move.Item;
                    var original=new GridShapeBuilder(item.modifiedShape).Build();
                    history.Add((item,item.parentInventory,original));
                    int units=item.unitCount;
                    if(slot.TryAcceptOnce(units)!=units || item.parentInventory!=move.Destination) break;
                    pending.RemoveAt(index);
                }
                if(pending.Count==0) return true;
            }
            catch(Exception ex)
            {
                UnityEngine.Debug.LogException(ex);
            }
            for(int i=history.Count-1;i>=0;i--)
            {
                var (item,source,shape)=history[i];
                try
                {
                    if(item.parentInventory==source)
                    {
                        item.modifiedShape=shape;
                        continue;
                    }
                    var slot=WholeSlot(source,item,shape);
                    if(slot!=null) slot.TryAcceptOnce(item.unitCount);
                    if(item.parentInventory==null && source.CheckShapePlacement(item,shape,new List<GameItem>()))
                    {
                        item.modifiedShape=shape;
                        source.UncheckedAccept(item);
                    }
                    restored &= item.parentInventory==source;
                }
                catch(Exception ex)
                {
                    restored=false;
                    UnityEngine.Debug.LogException(ex);
                }
            }
            return false;
        }
    }
}
