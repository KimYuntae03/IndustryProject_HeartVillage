using System;
using System.Collections.Generic;

internal static class MedicationSchedule
{
    // 입력창에서 저장한 기기 현지 시각(자정 이후 분). 같은 시각에는 한 번만 알린다.
    public static int[] GetMinutes(LocalPlayerProfile profile)
    {
        if (profile?.doseMinutes == null) return Array.Empty<int>();

        var minutes = new List<int>();
        foreach (int minute in profile.doseMinutes)
        {
            if (minute >= 0 && minute < 24 * 60 && !minutes.Contains(minute))
                minutes.Add(minute);
        }
        minutes.Sort();
        return minutes.ToArray();
    }
}
