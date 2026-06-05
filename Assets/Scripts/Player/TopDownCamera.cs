using UnityEngine;

/// <summary>
/// RPG 俯视摄像机：固定角度从上方跟随玩家
/// 滚轮缩放，不旋转
/// </summary>
public class TopDownCamera : MonoBehaviour
{
    [Header("目标")]
    public Transform target;

    [Header("角度与距离")]
    public float followHeight = 12f;    // 摄像机高度
    public float followDistance = 4f;   // 后方偏移
    public float pitchAngle = 55f;      // 俯视角度（度）

    [Header("缩放")]
    public float minZoom = 6f;
    public float maxZoom = 20f;
    public float zoomSpeed = 3f;
    public float zoomSmooth = 8f;

    [Header("平滑")]
    public float moveSmooth = 6f;

    private float currentZoom;

    void Start()
    {
        currentZoom = followHeight;
        if (target == null)
            target = GameObject.FindGameObjectWithTag("Player")?.transform;

        // RPG 视角显示鼠标
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void LateUpdate()
    {
        if (target == null) return;

        // 鼠标滚轮缩放
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        currentZoom -= scroll * zoomSpeed;
        currentZoom = Mathf.Clamp(currentZoom, minZoom, maxZoom);

        // 平滑缩放
        float targetZoom = Mathf.Lerp(transform.position.y - target.position.y, currentZoom, zoomSmooth * Time.deltaTime);

        // 计算摄像机位置：在目标后方上方
        float pitchRad = pitchAngle * Mathf.Deg2Rad;
        float height = targetZoom * Mathf.Sin(pitchRad);
        float back = targetZoom * Mathf.Cos(pitchRad);

        Vector3 targetPos = target.position + Vector3.up * height - Vector3.forward * back;

        transform.position = Vector3.Lerp(transform.position, targetPos, moveSmooth * Time.deltaTime);
        transform.rotation = Quaternion.Euler(pitchAngle, 0, 0);
    }
}
