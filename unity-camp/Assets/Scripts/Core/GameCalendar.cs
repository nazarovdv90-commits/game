using System;

namespace DalnyRubezh
{
    /// <summary>
    /// Игровое время. Месяц = 30 дней [СОГЛАСОВАНО]. Названия месяцев и год кампании - [ПРЕДВАРИТЕЛЬНО].
    /// Минуты считаются от начала кампании (первый день местной весны, если сценарий не задал иное).
    /// </summary>
    public class GameCalendar
    {
        public static readonly string[] MonthNames =
        {
            "января", "февраля", "марта", "апреля", "мая", "июня",
            "июля", "августа", "сентября", "октября", "ноября", "декабря"
        };
        public static readonly string[] MonthNamesNom =
        {
            "Январь", "Февраль", "Март", "Апрель", "Май", "Июнь",
            "Июль", "Август", "Сентябрь", "Октябрь", "Ноябрь", "Декабрь"
        };

        public double Minutes;               // от начала кампании
        public int StartMonth;               // 0-based: месяц первого дня
        public SeasonId StartSeason;
        public ClimateProfile Profile;

        public int DayIndex { get { return (int)(Minutes / 1440.0); } }       // 0 = первый день
        public int DayNumber { get { return DayIndex + 1; } }
        public float HourOfDay { get { return (float)((Minutes % 1440.0) / 60.0); } }
        public int MinuteOfDay { get { return (int)(Minutes % 1440.0); } }
        public int MonthIndex { get { return ((StartMonth * GameConfig.DaysPerMonth + DayIndex) / GameConfig.DaysPerMonth) % 12; } }
        public int DayOfMonth { get { return (StartMonth * GameConfig.DaysPerMonth + DayIndex) % GameConfig.DaysPerMonth + 1; } }
        public int Year { get { return DayIndex / (12 * GameConfig.DaysPerMonth) + 1; } }
        public SeasonId BaseSeason { get { return Profile.SeasonAtDay(DayIndex, StartSeason); } }

        public float Dawn, Dusk;
        public void RefreshDaylight(SeasonId s) { Profile.Daylight(s, out Dawn, out Dusk); }
        public bool IsNight { get { float h = HourOfDay; return h < Dawn || h >= Dusk; } }
        public float NightHours { get { return 24f - (Dusk - Dawn); } }

        public string TimeText()
        {
            int m = MinuteOfDay;
            return (m / 60).ToString("00") + ":" + (m % 60).ToString("00");
        }

        public string DateText() { return DayOfMonth + " " + MonthNames[MonthIndex] + " · " + (10001-Year) + " до н. э."; }

        /// <summary>Сколько раз за интервал [from, from+len) наступит заданный час суток.</summary>
        public static int CountHourMarks(double fromMin, double lenMin, float hour)
        {
            double markMin = hour * 60.0;
            double firstDay = Math.Floor(fromMin / 1440.0);
            int n = 0;
            for (int d = (int)firstDay; d <= (int)Math.Floor((fromMin + lenMin) / 1440.0) + 1; d++)
            {
                double t = d * 1440.0 + markMin;
                if (t >= fromMin && t < fromMin + lenMin) n++;
            }
            return n;
        }

        /// <summary>Месяц начала кампании: первый день местной весны (север - март, юг - сентябрь).</summary>
        public static int StartMonthFor(bool southern) { return southern ? 8 : 2; }
    }
}
