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
        public Vector2 Threshold => Project(Columns*.5f,0);
        public const float RunnerWidth=1.75f, RunnerLength=6;
        public bool OnRunner(Vector2 p)
        {
            var a=Axes(p);
            float along=a.x+Columns*.5f;
            return along>=0 && along<=RunnerLength && Mathf.Abs(a.y)<=RunnerWidth;
        }
        public Vector2 Corner(int i,int j) => Project(i-Columns*.5f,j-Rows*.5f);
        static Vector2 Project(float u,float v)
        {
            MoonForge.Geometry.Project(u,v,out float x,out float y);
            return new(x,y);
        }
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

        public const int Steps=8;
        public const float StepRise=11, HalfOpening=3, Lane=HalfOpening-.9f;
        public float Progress(Vector2 p) => Axes(p).x-Columns*.5f;
        public float Side(Vector2 p) => Axes(p).y;
        public Vector2 OnSteps(float u,float v) => Threshold+Project(u,v);
        public Vector2 Display(Vector2 p)
        {
            float depth=Mathf.Clamp(Progress(p)*2,0,Steps);
            return p+new Vector2(0,Mathf.Floor(depth+.001f)*StepRise);
        }

        // The rectangular approach starts at the normal wall clearance. The side
        // limits remain active until the feet have returned to the main floor.
        public Vector2 Move(Vector2 from,Vector2 next,bool open)
        {
            const float lip=-EclipseLayout.Inset/(2*Dy);
            if(!open || Progress(next)<=lip) return Clamp(next,EclipseLayout.Inset);
            if(Progress(from)<=lip+.001f && Mathf.Abs(Side(next))>Lane)
                return Clamp(next,EclipseLayout.Inset);
            return OnSteps(Mathf.Min(Progress(next),Steps*.5f+1.25f),Mathf.Clamp(Side(next),-Lane,Lane));
        }
    }
}
