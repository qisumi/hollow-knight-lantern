using System;

namespace Wayfinder {
// Same numbering as DirectionUtils.GetCardinalDirection, used by HealthManager.
internal enum NailSide { None=-1, Right=0, Up=1, Left=2, Down=3 }

internal struct AimChoice {
    internal const float Radius=5.5f;
    readonly bool canDown;
    readonly NailSide forward;
    float best;
    internal NailSide Side { get; private set; }

    internal AimChoice(bool air,bool facingRight){
        canDown=air;
        forward=facingRight?NailSide.Right:NailSide.Left;
        best=Radius*Radius;
        Side=NailSide.None;
    }

    // Respect the native vertical dead zone, plus discrete buttons on diagonals.
    internal static bool Manual(float y,bool up,bool down)=>up||down||Math.Abs(y)>.5f;

    internal NailSide Direction(float x,float y){
        if(Math.Abs(y)>Math.Abs(x)){
            if(y>0)return NailSide.Up;
            if(canDown)return NailSide.Down;
            // A low crawler on the floor is still a horizontal target.
            if(Math.Abs(x)<.1f||y< -1f)return NailSide.None;
        }
        return x>0?NailSide.Right:x<0?NailSide.Left:forward;
    }

    // Exact ties prefer the side already faced, then a fixed direction so
    // changes in the order of physics results cannot flip an otherwise even tie.
    int Rank(NailSide side)=>side==forward?-1:(int)side;
    internal bool Closer(float distanceSquared,NailSide side)=>
        side!=NailSide.None&&(distanceSquared<best||
        (distanceSquared==best&&(Side==NailSide.None||Rank(side)<Rank(Side))));
    internal void Accept(float distanceSquared,NailSide side){
        best=distanceSquared;
        Side=side;
    }
}
}
