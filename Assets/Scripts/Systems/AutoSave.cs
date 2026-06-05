using System.Collections;
using UnityEngine;

/// <summary>
/// 自动存档：每隔 N 秒自动保存 + 手动 F5 保存
/// </summary>
public class AutoSave : MonoBehaviour
{
    public float autoSaveInterval = 60f; // 每 60 秒自动保存
    public KeyCode manualSaveKey = KeyCode.F5;
    public TextMesh saveIndicator; // 3D 文字提示（可选）

    void Start()
    {
        StartCoroutine(AutoSaveLoop());
    }

    void Update()
    {
        if (Input.GetKeyDown(manualSaveKey))
        {
            SaveManager.Instance?.SaveGame();
            ShowIndicator("已保存");
        }
    }

    IEnumerator AutoSaveLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(autoSaveInterval);
            SaveManager.Instance?.SaveGame();
            ShowIndicator("自动保存中...");
        }
    }

    void ShowIndicator(string msg)
    {
        Debug.Log($"[AutoSave] {msg}");
        if (saveIndicator != null)
        {
            saveIndicator.text = msg;
            StartCoroutine(ClearIndicator(2f));
        }
    }

    IEnumerator ClearIndicator(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (saveIndicator != null)
            saveIndicator.text = "";
    }
}
