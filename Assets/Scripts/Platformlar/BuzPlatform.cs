using UnityEngine;

/// <summary>
/// Kaygan buz platformu: oyuncu üzerindeyken hızlanması ve durması çok zorlaşır.
/// Tüm iş "tutunma" değerinde; oyuncu kontrol scripti bunu okur.
/// </summary>
public class BuzPlatform : Yuzey
{
    void Reset() => tutunma = 0.06f;
}
