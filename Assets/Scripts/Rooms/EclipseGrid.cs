using UnityEngine;

namespace RogueLike25D.Rooms
{
    // Grid units project to half a diamond. Both artwork and movement use these axes.
    public readonly struct EclipseGrid
    {
        public readonly int Columns, Rows;
        public const float Dx=45, Dy=18.75f;
        public EclipseGrid(int columns,int rows) { Columns=columns; Rows=rows; }
        static bool Allowed(int n) => n>=20 && n<=32 && n%4==0;
        public bool Valid => Allowed(Columns) && Allowed(Rows);
        public float Width => (Columns+Rows)*Dx;
        public float Height => (Columns+Rows)*Dy;
        public Vector2 North => Corner(0,0);
        public Vector2 East => Corner(Columns,0);
        public Vector2 Corner(int i,int j) => Project(i-Columns*.5f,j-Rows*.5f);
        static Vector2 Project(float u,float v) => new((u-v)*Dx,(u+v)*Dy);
        static Vector2 Axes(Vector2 p) => new((p.y/Dy+p.x/Dx)*.5f,(p.y/Dy-p.x/Dx)*.5f);

        public bool Inside(Vector2 p,float margin)
        {
            var a=Axes(p);
            return Mathf.Abs(a.x)<=Columns*.5f-margin/(2*Dy) &&
                   Mathf.Abs(a.y)<=Rows*.5f-margin/(2*Dy);
        }
        public Vector2 Clamp(Vector2 p,float margin)
        {
            var a=Axes(p);
            float u=Columns*.5f-margin/(2*Dy), v=Rows*.5f-margin/(2*Dy);
            return Project(Mathf.Clamp(a.x,-u,u),Mathf.Clamp(a.y,-v,v));
        }
    }
}
