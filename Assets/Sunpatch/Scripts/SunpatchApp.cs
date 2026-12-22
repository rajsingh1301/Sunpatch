using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Sunpatch
{
    /// <summary>
    /// Sunpatch: see where sunlight from your real window will land in your room, at any
    /// hour and on any day of the year. Touch a controller to the glass to place the window,
    /// tell Sunpatch which way it faces, then scrub through the day. The sunlit patch slides
    /// across your real floor in passthrough, the sun's path hangs outside the window, and a
    /// sun-hours map shows which spots get the most direct light, for plants, a desk or a sofa.
    /// </summary>
    public class SunpatchApp : MonoBehaviour
    {
        const int StepMinutes = 10;
        const float SunDistance = 6f;            // how far outside the window the sun and its path are drawn
        const float PlaybackMinutesPerSecond = 60f;
        const float HeatRefreshSeconds = 0.25f;

        static readonly Place[] Places =
        {
            new Place("New Delhi", 28.61f, 77.21f, 5.5f),
            new Place("Mumbai", 19.08f, 72.88f, 5.5f),
            new Place("Bengaluru", 12.97f, 77.59f, 5.5f),
            new Place("London", 51.51f, -0.13f, 0f),
            new Place("Berlin", 52.52f, 13.40f, 1f),
            new Place("New York", 40.71f, -74.01f, -5f),
            new Place("San Jose", 37.34f, -121.89f, -8f),
            new Place("Tokyo", 35.68f, 139.69f, 9f),
            new Place("Sydney", -33.87f, 151.21f, 10f),
        };

        static readonly string[] MonthNames = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
        static readonly int[] MonthStartDay = { 1, 32, 60, 91, 121, 152, 182, 213, 244, 274, 305, 335 };

        SunpatchXrRig _rig;
        readonly SunlightModel _window = new SunlightModel();
        readonly SunHoursGrid _grid = new SunHoursGrid();
        int _placeIndex;

        bool _setupMode = true;
        bool _playing;
        bool _showHeat;
        float _day = 172f;        // day of year, kept as a float so the stick can scrub smoothly
        float _minutes = 12 * 60f;
        bool _geometryDirty = true;
        bool _heatDirty = true;
        float _lastHeatTime = -10f;
        bool _hasPin;
        Vector3 _pin;
        readonly float[] _pinMonthHours = new float[12];
        float _pinTodayHours;

        // Visuals
        LineRenderer _frame;
        Transform _glass;
        LineRenderer _compass;
        TextMesh _compassLabel;
        Transform _sun;
        LineRenderer _arc;
        readonly List<TextMesh> _hourLabels = new List<TextMesh>();
        Mesh _patchMesh;
        GameObject _patchObject;
        readonly LineRenderer[] _beams = new LineRenderer[4];
        Mesh _heatMesh;
        GameObject _heatObject;
        Transform _pinMarker;
        TextMesh _pinLabel;
        LineRenderer _pointer;
        Transform _panel;
        TextMesh _panelText;
        TextMesh _hintText;
        readonly LineRenderer[] _monthBars = new LineRenderer[12];
        TextMesh _monthLabels;
        readonly Vector3[] _patch = new Vector3[4];

        void Start()
        {
            var rigGo = new GameObject("Sunpatch XR Rig");
            _rig = rigGo.AddComponent<SunpatchXrRig>();
            _rig.Build();
            SunpatchPlatform.AttachManager(rigGo);
            SunpatchPlatform.EnablePassthrough(true);

            _placeIndex = PlaceForThisTimeZone();
            _window.Place = Places[_placeIndex];
            JumpToNow();

            BuildWindowVisuals();
            BuildSunVisuals();
            BuildFloorVisuals();
            BuildPanel();
        }

        // ---------- set-up ----------

        static int PlaceForThisTimeZone()
        {
            float offset = (float)TimeZoneInfo.Local.BaseUtcOffset.TotalHours;
            for (int i = 0; i < Places.Length; i++)
            {
                if (Mathf.Abs(Places[i].UtcOffset - offset) < 0.01f) return i;
            }
            return 0;
        }

        void JumpToNow()
        {
            DateTime now = DateTime.Now;
            _day = Mathf.Min(now.DayOfYear, 365);
            _minutes = now.Hour * 60 + now.Minute;
            _heatDirty = true;
            _geometryDirty = true;
        }

        void BuildWindowVisuals()
        {
            _frame = SunpatchMaterials.MakeLine(transform, "Window frame", 0.01f, new Color(0.55f, 0.85f, 1f));
            _frame.positionCount = 5;
            var glass = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(glass.GetComponent<Collider>());
            glass.name = "Glass";
            glass.transform.SetParent(transform, false);
            glass.GetComponent<Renderer>().sharedMaterial = SunpatchMaterials.Solid(new Color(0.55f, 0.85f, 1f, 0.12f));
            _glass = glass.transform;

            _compass = SunpatchMaterials.MakeLine(transform, "North arrow", 0.012f, new Color(1f, 0.3f, 0.3f));
            _compass.positionCount = 5;
            _compassLabel = SunpatchMaterials.MakeLabel(transform, "N", 0.012f, new Color(1f, 0.3f, 0.3f));
            _compassLabel.text = "N";
        }

        void BuildSunVisuals()
        {
            var sun = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(sun.GetComponent<Collider>());
            sun.name = "Sun";
            sun.transform.SetParent(transform, false);
            sun.transform.localScale = Vector3.one * 0.35f;
            sun.GetComponent<Renderer>().sharedMaterial = SunpatchMaterials.Solid(new Color(1f, 0.85f, 0.2f));
            _sun = sun.transform;

            _arc = SunpatchMaterials.MakeLine(transform, "Sun path", 0.02f, new Color(1f, 0.8f, 0.2f, 0.7f));
            for (int i = 0; i < 24; i++)
            {
                var label = SunpatchMaterials.MakeLabel(transform, "Hour " + i, 0.03f, new Color(1f, 0.9f, 0.5f));
                label.gameObject.SetActive(false);
                _hourLabels.Add(label);
            }

            for (int i = 0; i < 4; i++)
            {
                _beams[i] = SunpatchMaterials.MakeLine(transform, "Beam " + i, 0.004f, new Color(1f, 0.9f, 0.4f, 0.35f));
                _beams[i].positionCount = 2;
            }
        }

        void BuildFloorVisuals()
        {
            _patchObject = new GameObject("Sun patch");
            _patchObject.transform.SetParent(transform, false);
            _patchMesh = new Mesh { name = "Sun patch" };
            _patchMesh.vertices = new Vector3[4];
            _patchMesh.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 }; // both faces
            _patchObject.AddComponent<MeshFilter>().sharedMesh = _patchMesh;
            _patchObject.AddComponent<MeshRenderer>().sharedMaterial = SunpatchMaterials.Solid(new Color(1f, 0.85f, 0.3f, 0.45f));

            _heatObject = new GameObject("Sun hours map");
            _heatObject.transform.SetParent(transform, false);
            _heatMesh = new Mesh { name = "Sun hours map" };
            _heatMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            _heatObject.AddComponent<MeshFilter>().sharedMesh = _heatMesh;
            _heatObject.AddComponent<MeshRenderer>().sharedMaterial = SunpatchMaterials.Solid(Color.white);
            _heatObject.SetActive(false);

            var pin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(pin.GetComponent<Collider>());
            pin.name = "Pinned spot";
            pin.transform.SetParent(transform, false);
            pin.transform.localScale = new Vector3(0.12f, 0.01f, 0.12f);
            pin.GetComponent<Renderer>().sharedMaterial = SunpatchMaterials.Solid(new Color(0.3f, 1f, 0.45f));
            _pinMarker = pin.transform;
            _pinLabel = SunpatchMaterials.MakeLabel(transform, "Pin label", 0.02f, new Color(0.6f, 1f, 0.7f));
            pin.SetActive(false);
            _pinLabel.gameObject.SetActive(false);

            _pointer = SunpatchMaterials.MakeLine(transform, "Pointer", 0.004f, new Color(1f, 1f, 1f, 0.6f));
            _pointer.positionCount = 2;
        }

        void BuildPanel()
        {
            _panel = new GameObject("Panel").transform;
            _panel.SetParent(transform, false);
            var bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(bg.GetComponent<Collider>());
            bg.transform.SetParent(_panel, false);
            bg.transform.localPosition = new Vector3(0f, 0f, 0.002f);
            bg.transform.localScale = new Vector3(0.24f, 0.2f, 1f);
            bg.GetComponent<Renderer>().sharedMaterial = SunpatchMaterials.Solid(new Color(0.05f, 0.07f, 0.1f, 0.8f));

            _panelText = SunpatchMaterials.MakeLabel(_panel, "Text", 0.0042f, Color.white);
            _panelText.anchor = TextAnchor.UpperLeft;
            _panelText.alignment = TextAlignment.Left;
            _panelText.transform.localPosition = new Vector3(-0.112f, 0.092f, 0f);

            for (int i = 0; i < 12; i++)
            {
                _monthBars[i] = SunpatchMaterials.MakeLine(_panel, "Month " + i, 0.009f, new Color(0.3f, 1f, 0.45f));
                _monthBars[i].useWorldSpace = false;
                _monthBars[i].positionCount = 2;
            }
            _monthLabels = SunpatchMaterials.MakeLabel(_panel, "Months", 0.0032f, new Color(0.7f, 0.8f, 0.9f));
            _monthLabels.text = "J  F  M  A  M  J  J  A  S  O  N  D";
            _monthLabels.transform.localPosition = new Vector3(-0.002f, -0.088f, 0f);

            _hintText = SunpatchMaterials.MakeLabel(transform, "Hint", 0.006f, new Color(1f, 1f, 1f, 0.9f));
        }

        // ---------- per frame ----------

        void Update()
        {
            if (_rig == null || _rig.Head == null) return;
            var right = _rig.Right;
            var left = _rig.Left;

            if (right.SecondaryDown)
            {
                _setupMode = !_setupMode;
                _playing = false;
                SunpatchPlatform.Haptic(true, 0.4f, 40);
            }
            if (left.SecondaryDown) NextPlace();
            if (left.PrimaryDown) JumpToNow();

            if (_setupMode) UpdateSetup(right, left);
            else UpdateExplore(right);

            Vector3 sunDir = CurrentSunDirection(out var sun);
            if (_geometryDirty)
            {
                DrawWindow();
                DrawSunPath();
                if (_hasPin) ComputePin();
                _geometryDirty = false;
            }
            DrawSun(sun, sunDir);
            DrawPatch(sunDir);
            UpdateHeat();
            UpdatePointer();
            UpdatePanel(sun, sunDir);
            FaceLabels();
        }

        void NextPlace()
        {
            _placeIndex = (_placeIndex + 1) % Places.Length;
            _window.Place = Places[_placeIndex];
            _geometryDirty = true;
            _heatDirty = true;
            SunpatchPlatform.Haptic(false, 0.3f, 30);
        }

        void UpdateSetup(SunpatchXrRig.ControllerState right, SunpatchXrRig.ControllerState left)
        {
            float dt = Time.deltaTime;
            if (right.TriggerDown)
            {
                // On the headset: hold the controller against the glass and pull the trigger.
                // In the Editor: the window goes 2 m along the mouse ray.
                Vector3 p = _rig.HasXrHead
                    ? _rig.RightHand.position
                    : _rig.RightHand.position + _rig.RightHand.forward * 2f;
                Vector3 toHead = _rig.Head.position - p;
                toHead.y = 0f;
                if (toHead.sqrMagnitude > 0.01f) _window.Inward = toHead.normalized;
                _window.Center = p;
                SunpatchPlatform.Haptic(true, 0.8f, 80);
                MarkWindowChanged();
            }

            if (right.Stick.sqrMagnitude > 0.04f)
            {
                _window.Width = Mathf.Clamp(_window.Width + right.Stick.x * dt * 0.6f, 0.3f, 4f);
                _window.Height = Mathf.Clamp(_window.Height + right.Stick.y * dt * 0.6f, 0.3f, 3f);
                MarkWindowChanged();
            }
            if (Mathf.Abs(left.Stick.x) > 0.2f)
            {
                _window.FacingDeg = Mathf.Repeat(_window.FacingDeg + left.Stick.x * dt * 45f, 360f);
                MarkWindowChanged();
            }
            if (Mathf.Abs(left.Stick.y) > 0.2f)
            {
                Vector3 c = _window.Center;
                c.y = Mathf.Clamp(c.y + left.Stick.y * dt * 0.4f, _window.Height * 0.5f + 0.02f, 4f);
                _window.Center = c;
                MarkWindowChanged();
            }
        }

        void MarkWindowChanged()
        {
            _geometryDirty = true;
            _heatDirty = true;
        }

        void UpdateExplore(SunpatchXrRig.ControllerState right)
        {
            float dt = Time.deltaTime;
            if (right.PrimaryDown)
            {
                _playing = !_playing;
                SunpatchPlatform.Haptic(true, 0.3f, 30);
            }
            if (right.GripDown)
            {
                _showHeat = !_showHeat;
                _heatObject.SetActive(_showHeat);
                SunpatchPlatform.Haptic(true, 0.3f, 30);
            }

            float before = _minutes;
            if (_playing) _minutes += dt * PlaybackMinutesPerSecond;
            if (Mathf.Abs(right.Stick.x) > 0.2f) _minutes += right.Stick.x * dt * 180f;
            if (Mathf.Abs(right.Stick.y) > 0.2f)
            {
                float oldDay = Mathf.Floor(_day);
                _day += right.Stick.y * dt * 30f;
                if (_day < 1f) _day += 365f;
                if (_day >= 366f) _day -= 365f;
                if (Mathf.Floor(_day) != oldDay)
                {
                    _geometryDirty = true;
                    _heatDirty = true;
                }
            }
            if (_minutes >= 24 * 60) _minutes -= 24 * 60;
            if (_minutes < 0) _minutes += 24 * 60;

            // A soft tick on the hour while the day plays, so you can feel time passing.
            if (_playing && Mathf.Floor(before / 60f) != Mathf.Floor(_minutes / 60f))
                SunpatchPlatform.Haptic(true, 0.15f, 15);

            if (right.TriggerDown && PointerFloorHit(out Vector3 hit))
            {
                _pin = hit;
                _hasPin = true;
                ComputePin();
                SunpatchPlatform.Haptic(true, 0.7f, 60);
            }
        }

        int DayOfYear => Mathf.Clamp(Mathf.FloorToInt(_day), 1, 365);

        Vector3 CurrentSunDirection(out SolarPosition.Sun sun)
        {
            sun = SolarPosition.Compute(_window.Place, DayOfYear, _minutes);
            return _window.SunDirection(sun);
        }

        bool PointerFloorHit(out Vector3 hit)
        {
            hit = Vector3.zero;
            Vector3 o = _rig.RightHand.position;
            Vector3 d = _rig.RightHand.forward;
            if (d.y > -0.02f) return false;
            float t = -o.y / d.y;
            if (t > 10f) return false;
            hit = o + d * t;
            return true;
        }

        void ComputePin()
        {
            Vector3 p = _pin + Vector3.up * 0.01f;
            for (int m = 0; m < 12; m++)
                _pinMonthHours[m] = _window.SunHours(p, MonthStartDay[m] + 20, StepMinutes);
            _pinTodayHours = _window.SunHours(p, DayOfYear, StepMinutes);
            _pinMarker.gameObject.SetActive(true);
            _pinLabel.gameObject.SetActive(true);
            _pinMarker.position = _pin + Vector3.up * 0.005f;
            _pinLabel.transform.position = _pin + Vector3.up * 0.12f;
            _pinLabel.text = _pinTodayHours.ToString("0.0") + " h of sun";
        }

        // ---------- drawing ----------

        void DrawWindow()
        {
            for (int i = 0; i < 5; i++) _frame.SetPosition(i, _window.Corner(i % 4));
            _glass.position = _window.Center;
            _glass.rotation = Quaternion.LookRotation(_window.Inward, Vector3.up);
            _glass.localScale = new Vector3(_window.Width, _window.Height, 1f);

            // North arrow on the floor under the window, from the compass bearing the window faces.
            Vector3 baseP = new Vector3(_window.Center.x, 0.01f, _window.Center.z) + _window.Inward * 0.5f;
            float northYaw = _window.OutwardYawDeg - _window.FacingDeg;
            Vector3 n = Quaternion.Euler(0f, northYaw, 0f) * Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, n);
            Vector3 tip = baseP + n * 0.35f;
            _compass.SetPosition(0, baseP - n * 0.1f);
            _compass.SetPosition(1, tip);
            _compass.SetPosition(2, tip - n * 0.08f + side * 0.05f);
            _compass.SetPosition(3, tip - n * 0.08f - side * 0.05f);
            _compass.SetPosition(4, tip);
            _compassLabel.transform.position = tip + n * 0.06f + Vector3.up * 0.03f;
        }

        void DrawSunPath()
        {
            var points = new List<Vector3>();
            foreach (var l in _hourLabels) l.gameObject.SetActive(false);
            for (int m = 0; m <= 24 * 60; m += 15)
            {
                var s = SolarPosition.Compute(_window.Place, DayOfYear, m);
                if (!s.IsUp) continue;
                Vector3 p = _window.Center + _window.SunDirection(s) * SunDistance;
                points.Add(p);
                if (m % 60 == 0 && m / 60 < _hourLabels.Count)
                {
                    var label = _hourLabels[m / 60];
                    label.gameObject.SetActive(true);
                    label.text = (m / 60).ToString("00") + ":00";
                    label.transform.position = p + Vector3.up * 0.25f;
                }
            }
            _arc.positionCount = points.Count;
            for (int i = 0; i < points.Count; i++) _arc.SetPosition(i, points[i]);
        }

        void DrawSun(SolarPosition.Sun sun, Vector3 sunDir)
        {
            _sun.gameObject.SetActive(sun.IsUp);
            _sun.position = _window.Center + sunDir * SunDistance;
        }

        void DrawPatch(Vector3 sunDir)
        {
            bool lit = _window.FloorPatch(sunDir, _patch);
            _patchObject.SetActive(lit);
            for (int i = 0; i < 4; i++) _beams[i].enabled = lit;
            if (!lit) return;
            var verts = new Vector3[4];
            for (int i = 0; i < 4; i++)
            {
                verts[i] = _patch[i] + Vector3.up * 0.004f;
                _beams[i].SetPosition(0, _window.Corner(i));
                _beams[i].SetPosition(1, verts[i]);
            }
            _patchMesh.vertices = verts;
            _patchMesh.RecalculateBounds();
        }

        void UpdateHeat()
        {
            if (!_showHeat || !_heatDirty) return;
            if (Time.time - _lastHeatTime < HeatRefreshSeconds) return;
            _lastHeatTime = Time.time;
            _heatDirty = false;

            _grid.Compute(_window, DayOfYear, StepMinutes);
            var verts = new List<Vector3>();
            var colors = new List<Color>();
            var tris = new List<int>();
            float scale = Mathf.Max(_grid.MaxHours, 1f);
            for (int r = 0; r < _grid.Rows; r++)
            {
                for (int c = 0; c < _grid.Columns; c++)
                {
                    float h = _grid.Hours[r * _grid.Columns + c];
                    if (h <= 0f) continue;
                    Color col = HeatColor(h / scale);
                    int v = verts.Count;
                    Vector3 up = Vector3.up * 0.003f;
                    verts.Add(_grid.CellCorner(c, r) + up);
                    verts.Add(_grid.CellCorner(c + 1, r) + up);
                    verts.Add(_grid.CellCorner(c + 1, r + 1) + up);
                    verts.Add(_grid.CellCorner(c, r + 1) + up);
                    for (int k = 0; k < 4; k++) colors.Add(col);
                    tris.AddRange(new[] { v, v + 1, v + 2, v, v + 2, v + 3, v, v + 2, v + 1, v, v + 3, v + 2 });
                }
            }
            _heatMesh.Clear();
            _heatMesh.SetVertices(verts);
            _heatMesh.SetColors(colors);
            _heatMesh.SetTriangles(tris, 0);
            _heatMesh.RecalculateBounds();
        }

        static Color HeatColor(float t)
        {
            // Little sun: cool blue. Lots of sun: yellow, then red.
            Color low = new Color(0.2f, 0.45f, 1f, 0.35f);
            Color mid = new Color(1f, 0.9f, 0.2f, 0.5f);
            Color high = new Color(1f, 0.25f, 0.1f, 0.6f);
            return t < 0.5f ? Color.Lerp(low, mid, t * 2f) : Color.Lerp(mid, high, (t - 0.5f) * 2f);
        }

        void UpdatePointer()
        {
            Vector3 o = _rig.RightHand.position;
            Vector3 end = PointerFloorHit(out Vector3 hit) ? hit : o + _rig.RightHand.forward * 3f;
            bool show = !_setupMode && _rig.Right.Tracked;
            _pointer.enabled = show;
            if (!show) return;
            _pointer.SetPosition(0, o);
            _pointer.SetPosition(1, end);
        }

        void UpdatePanel(SolarPosition.Sun sun, Vector3 sunDir)
        {
            // On the left wrist when the controller is tracked, otherwise lower left of the view.
            if (_rig.Left.Tracked)
            {
                _panel.position = _rig.LeftHand.position + _rig.LeftHand.up * 0.13f;
            }
            else
            {
                Transform h = _rig.Head;
                _panel.position = h.position + h.forward * 0.6f - h.right * 0.22f - h.up * 0.12f;
            }
            _panel.rotation = Quaternion.LookRotation(_panel.position - _rig.Head.position, Vector3.up);

            var sb = new StringBuilder();
            sb.AppendLine("SUNPATCH  " + _window.Place.Name);
            sb.AppendLine(DateLabel(DayOfYear) + "   " + TimeLabel(_minutes) + (_playing ? "   playing" : ""));
            if (sun.IsUp)
                sb.AppendLine("Sun " + sun.ElevationDeg.ToString("0") + "° up, bearing " + sun.AzimuthDeg.ToString("0") + "° " + SolarPosition.Compass(sun.AzimuthDeg));
            else
                sb.AppendLine("The sun is down");
            sb.AppendLine("Window faces " + _window.FacingDeg.ToString("0") + "° " + SolarPosition.Compass(_window.FacingDeg)
                + ", " + _window.Width.ToString("0.0") + " x " + _window.Height.ToString("0.0") + " m");
            if (_window.FloorPatch(sunDir, _patch))
                sb.AppendLine("Sun on the floor: " + SunlightModel.PatchArea(_patch).ToString("0.0") + " m²");
            else
                sb.AppendLine(sun.IsUp ? "No direct sun through this window now" : "");
            if (_showHeat) sb.AppendLine("Sun-hours map: up to " + _grid.MaxHours.ToString("0.0") + " h today");
            if (_hasPin) sb.AppendLine("Pinned spot: " + _pinTodayHours.ToString("0.0") + " h today, by month:");
            _panelText.text = sb.ToString();

            for (int i = 0; i < 12; i++)
            {
                _monthBars[i].enabled = _hasPin;
                if (!_hasPin) continue;
                float x = -0.088f + i * 0.016f;
                float hgt = Mathf.Clamp(_pinMonthHours[i] / 12f, 0f, 1f) * 0.05f + 0.001f;
                _monthBars[i].SetPosition(0, new Vector3(x, -0.08f, 0f));
                _monthBars[i].SetPosition(1, new Vector3(x, -0.08f + hgt, 0f));
            }
            _monthLabels.gameObject.SetActive(_hasPin);

            _hintText.text = _setupMode
                ? "SET UP: touch the glass and pull the trigger to place the window\nRight stick: width and height   Left stick: facing and height\nY: next city   X: now   B: explore"
                : "EXPLORE: right stick scrubs the time (left/right) and the date (up/down)\nA: play the day   Grip: sun-hours map   Trigger on the floor: pin a spot\nY: next city   X: now   B: set up";
            Transform head = _rig.Head;
            _hintText.transform.position = head.position + head.forward * 0.9f - head.up * 0.3f;
        }

        void FaceLabels()
        {
            Vector3 eye = _rig.Head.position;
            foreach (var l in _hourLabels)
                if (l.gameObject.activeSelf) Billboard(l.transform, eye);
            Billboard(_compassLabel.transform, eye);
            Billboard(_hintText.transform, eye);
            if (_hasPin) Billboard(_pinLabel.transform, eye);
        }

        static void Billboard(Transform t, Vector3 eye)
        {
            Vector3 d = t.position - eye;
            if (d.sqrMagnitude > 1e-6f) t.rotation = Quaternion.LookRotation(d, Vector3.up);
        }

        static string DateLabel(int dayOfYear)
        {
            int m = 11;
            while (m > 0 && dayOfYear < MonthStartDay[m]) m--;
            return (dayOfYear - MonthStartDay[m] + 1) + " " + MonthNames[m];
        }

        static string TimeLabel(float minutes)
        {
            int total = Mathf.FloorToInt(minutes);
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }
    }
}
