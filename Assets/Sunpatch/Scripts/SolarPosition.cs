using System;
using UnityEngine;

namespace Sunpatch
{
    /// <summary>A place on Earth: latitude and longitude in degrees, and its standard UTC offset in hours.</summary>
    [Serializable]
    public struct Place
    {
        public string Name;
        public float Latitude;   // north positive
        public float Longitude;  // east positive
        public float UtcOffset;  // hours, standard time

        public Place(string name, float latitude, float longitude, float utcOffset)
        {
            Name = name;
            Latitude = latitude;
            Longitude = longitude;
            UtcOffset = utcOffset;
        }
    }

    /// <summary>
    /// Where the sun is in the sky, from NOAA's general solar position equations
    /// (fractional-year series for the equation of time and declination).
    /// Accurate to well under a degree, which is plenty for sunlight on a floor.
    /// </summary>
    public static class SolarPosition
    {
        public struct Sun
        {
            public float ElevationDeg; // above the horizon, negative at night
            public float AzimuthDeg;   // compass bearing, clockwise from north
            public bool IsUp => ElevationDeg > 0f;
        }

        /// <param name="dayOfYear">1 to 365</param>
        /// <param name="minutesOfDay">local clock time in minutes after midnight</param>
        public static Sun Compute(Place place, int dayOfYear, float minutesOfDay)
        {
            double hour = minutesOfDay / 60.0;
            double gamma = 2.0 * Math.PI / 365.0 * (dayOfYear - 1 + (hour - 12.0) / 24.0);

            double eqTime = 229.18 * (0.000075 + 0.001868 * Math.Cos(gamma) - 0.032077 * Math.Sin(gamma)
                - 0.014615 * Math.Cos(2 * gamma) - 0.040849 * Math.Sin(2 * gamma));
            double decl = 0.006918 - 0.399912 * Math.Cos(gamma) + 0.070257 * Math.Sin(gamma)
                - 0.006758 * Math.Cos(2 * gamma) + 0.000907 * Math.Sin(2 * gamma)
                - 0.002697 * Math.Cos(3 * gamma) + 0.00148 * Math.Sin(3 * gamma);

            // True solar time in minutes, then the hour angle (0 at solar noon, positive in the afternoon).
            double timeOffset = eqTime + 4.0 * place.Longitude - 60.0 * place.UtcOffset;
            double trueSolar = minutesOfDay + timeOffset;
            double hourAngle = (trueSolar / 4.0 - 180.0) * Math.PI / 180.0;

            double lat = place.Latitude * Math.PI / 180.0;
            double cosZenith = Math.Sin(lat) * Math.Sin(decl) + Math.Cos(lat) * Math.Cos(decl) * Math.Cos(hourAngle);
            cosZenith = Math.Max(-1.0, Math.Min(1.0, cosZenith));
            double zenith = Math.Acos(cosZenith);

            // Azimuth measured from south, positive towards west, then turned into a compass bearing.
            double azFromSouth = Math.Atan2(Math.Sin(hourAngle),
                Math.Cos(hourAngle) * Math.Sin(lat) - Math.Tan(decl) * Math.Cos(lat));
            double azimuth = azFromSouth * 180.0 / Math.PI + 180.0;
            if (azimuth >= 360.0) azimuth -= 360.0;

            return new Sun
            {
                ElevationDeg = (float)(90.0 - zenith * 180.0 / Math.PI),
                AzimuthDeg = (float)azimuth
            };
        }

        /// <summary>
        /// Unit vector pointing from the room towards the sun, in world space.
        /// The window's outward direction (into the street) has world yaw <paramref name="outwardYawDeg"/>
        /// and compass bearing <paramref name="windowFacingDeg"/>, which ties the compass to the room.
        /// </summary>
        public static Vector3 ToWorld(Sun sun, float outwardYawDeg, float windowFacingDeg)
        {
            float yaw = outwardYawDeg + (sun.AzimuthDeg - windowFacingDeg);
            float el = sun.ElevationDeg * Mathf.Deg2Rad;
            Vector3 flat = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            return (flat * Mathf.Cos(el) + Vector3.up * Mathf.Sin(el)).normalized;
        }

        public static string Compass(float bearing)
        {
            string[] names = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            int i = Mathf.RoundToInt(Mathf.Repeat(bearing, 360f) / 45f) % 8;
            return names[i];
        }
    }
}
