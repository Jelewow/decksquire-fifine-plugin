using System;
using System.Globalization;
using System.IO;

namespace FifineTools.Battery
{
    internal sealed class BatteryCache
    {
        private readonly string directory;

        internal BatteryCache(string directory)
        {
            this.directory = directory;
        }

        internal BatteryReading? Read(string sourceId)
        {
            try
            {
                string text = File.ReadAllText(CachePath(sourceId));
                int value;
                if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) &&
                    value <= 100)
                {
                    return new BatteryReading(value, false);
                }
                BatteryLevel level;
                if (Enum.TryParse(text, out level) && Enum.IsDefined(typeof(BatteryLevel), text))
                {
                    return new BatteryReading(level, false);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return null;
        }

        internal void Save(string sourceId, BatteryReading reading)
        {
            try
            {
                Directory.CreateDirectory(directory);
                string path = CachePath(sourceId);
                string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    string value = reading.Percent.HasValue
                        ? reading.Percent.Value.ToString(CultureInfo.InvariantCulture) : reading.Level.ToString();
                    File.WriteAllText(temporary, value);
                    if (File.Exists(path))
                    {
                        File.Replace(temporary, path, null);
                    }
                    else
                    {
                        File.Move(temporary, path);
                    }
                }
                finally
                {
                    File.Delete(temporary);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        internal void Remove(string sourceId)
        {
            try { File.Delete(CachePath(sourceId)); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private string CachePath(string sourceId)
        {
            return Path.Combine(directory, sourceId + ".txt");
        }
    }
}
