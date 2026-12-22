using System.Collections.Generic;
using UnityEngine;

namespace Sunpatch
{
    /// <summary>
    /// A rectangular, upright window in a wall, and the geometry of direct sunlight
    /// coming through it onto the floor (the floor is the plane y = 0 of the floor-level
    /// tracking space). Walls around the window are treated as opaque; nothing else
    /// in the room casts shadows.
    /// </summary>
    public class SunlightModel
    {
        public Vector3 Center = new Vector3(0f, 1.4f, 2f);
        public Vector3 Inward = Vector3.back;   // from the glass into the room
        public float Width = 1.2f;
        public float Height = 1.4f;
        public float FacingDeg = 180f;          // compass bearing the window looks out to
        public Place Place;

        public Vector3 Outward => -Inward;
        public Vector3 Right => Vector3.Cross(Vector3.up, Outward).normalized;  // to your right as you face the glass
        public float OutwardYawDeg => Mathf.Atan2(Outward.x, Outward.z) * Mathf.Rad2Deg;
        public float SillHeight => Center.y - Height * 0.5f;

        public Vector3 Corner(int i)
        {
            // 0 bottom-left, 1 bottom-right, 2 top-right, 3 top-left, seen from inside.
            float sx = (i == 1 || i == 2) ? 0.5f : -0.5f;
            float sy = (i >= 2) ? 0.5f : -0.5f;
            return Center + Right * (sx * Width) + Vector3.up * (sy * Height);
        }

        public Vector3 SunDirection(SolarPosition.Sun sun)
        {
            return SolarPosition.ToWorld(sun, OutwardYawDeg, FacingDeg);
        }

        /// <summary>True when the sun is up and on the outside of the window, so light can come in.</summary>
        public bool SunFacesWindow(Vector3 sunDir)
        {
            return sunDir.y > 0.005f && Vector3.Dot(sunDir, Outward) > 0.005f;
        }

        /// <summary>
        /// The sunlit patch on the floor: each window corner pushed along the sunbeam down to y = 0.
        /// Returns false when no direct light comes in.
        /// </summary>
        public bool FloorPatch(Vector3 sunDir, Vector3[] corners)
        {
            if (!SunFacesWindow(sunDir) || SillHeight <= 0f) return false;
            for (int i = 0; i < 4; i++)
            {
                Vector3 c = Corner(i);
                corners[i] = c - sunDir * (c.y / sunDir.y);
                corners[i].y = 0f;
            }
            return true;
        }

        /// <summary>Does the straight line from this point towards the sun pass through the window opening?</summary>
        public bool IsLit(Vector3 point, Vector3 sunDir)
        {
            float facing = Vector3.Dot(sunDir, Outward);
            if (sunDir.y <= 0.005f || facing <= 0.005f) return false;
            float t = Vector3.Dot(Center - point, Outward) / facing;
            if (t <= 0f) return false;   // the point is outside, beyond the glass
            Vector3 local = point + sunDir * t - Center;
            return Mathf.Abs(Vector3.Dot(local, Right)) <= Width * 0.5f && Mathf.Abs(local.y) <= Height * 0.5f;
        }

        /// <summary>Sun directions through the day that can shine through the window, one per time step.</summary>
        public List<Vector3> UsefulSunDirections(int dayOfYear, int stepMinutes)
        {
            var dirs = new List<Vector3>();
            for (int m = stepMinutes / 2; m < 24 * 60; m += stepMinutes)
            {
                var sun = SolarPosition.Compute(Place, dayOfYear, m);
                if (!sun.IsUp) continue;
                Vector3 d = SunDirection(sun);
                if (SunFacesWindow(d)) dirs.Add(d);
            }
            return dirs;
        }

        /// <summary>Hours of direct sun a point gets on one day.</summary>
        public float SunHours(Vector3 point, int dayOfYear, int stepMinutes = 10)
        {
            int lit = 0;
            foreach (var d in UsefulSunDirections(dayOfYear, stepMinutes))
            {
                if (IsLit(point, d)) lit++;
            }
            return lit * stepMinutes / 60f;
        }

        /// <summary>Area of the floor patch in square metres (it is a parallelogram).</summary>
        public static float PatchArea(Vector3[] c)
        {
            Vector3 a = c[1] - c[0];
            Vector3 b = c[3] - c[0];
            return Mathf.Abs(a.x * b.z - a.z * b.x);
        }
    }

    /// <summary>A floor grid in front of the window, holding the hours of direct sun for each cell.</summary>
    public class SunHoursGrid
    {
        public const float CellSize = 0.1f;
        public const float SideMargin = 2f;   // metres beyond each side of the window
        public const float Depth = 5f;        // metres into the room
        public int Columns { get; private set; }
        public int Rows { get; private set; }
        public float[] Hours { get; private set; }
        public float MaxHours { get; private set; }

        Vector3 _origin;
        Vector3 _right;
        Vector3 _inward;

        public void Compute(SunlightModel window, int dayOfYear, int stepMinutes = 10)
        {
            _right = window.Right;
            _inward = new Vector3(window.Inward.x, 0f, window.Inward.z).normalized;
            float width = window.Width + 2f * SideMargin;
            Columns = Mathf.CeilToInt(width / CellSize);
            Rows = Mathf.CeilToInt(Depth / CellSize);
            Vector3 baseCenter = new Vector3(window.Center.x, 0f, window.Center.z);
            _origin = baseCenter - _right * (width * 0.5f);
            Hours = new float[Columns * Rows];
            MaxHours = 0f;

            var dirs = window.UsefulSunDirections(dayOfYear, stepMinutes);
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Columns; c++)
                {
                    Vector3 p = CellCenter(c, r);
                    int lit = 0;
                    foreach (var d in dirs)
                    {
                        if (window.IsLit(p, d)) lit++;
                    }
                    float h = lit * stepMinutes / 60f;
                    Hours[r * Columns + c] = h;
                    if (h > MaxHours) MaxHours = h;
                }
            }
        }

        public Vector3 CellCenter(int column, int row)
        {
            return _origin + _right * ((column + 0.5f) * CellSize) + _inward * ((row + 0.5f) * CellSize);
        }

        public Vector3 CellCorner(int column, int row)
        {
            return _origin + _right * (column * CellSize) + _inward * (row * CellSize);
        }
    }
}
