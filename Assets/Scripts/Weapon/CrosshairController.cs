using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 准星控制器：统一管理准星显示对象、基础扩散、扩散倍率、开火/移动/下蹲偏移及过渡显示
/// </summary>
public class CrosshairController : MonoBehaviour
{
    [Header("准星")]
    [Tooltip("准星")] public Image[] crossQuarterImgs;
    [Tooltip("瞄准时是否开启准星中心点")] public bool CrossCenterImgOn;
    [Tooltip("扩散倍率")] public float spreadMultiplier = 1f;
    [Tooltip("当前准星扩散（基础值，未乘倍率）")] private float currentExpandedDegree;
    [Tooltip("准星扩散过渡速度")] private float crossExpandSmoothSpeed = 20f;
    [Tooltip("最大扩散")] private float maxCrossDegree = 60f;
    [NonSerialized][Tooltip("停止射击时的回缩速度（像素/秒）")] public float recoverSpeed = 200f;
    [NonSerialized][Tooltip("换弹时的回缩速度（像素/秒）")] public float reloadRecoverSpeed = 220f;
    private Vector3[] crossCenterPos;//各准星线父空间中的中心点位置
    private float baseExpandedDegree;//由准星基线决定的固定基础扩散（不受倍率影响）
    //左、右、上、下 准星线对应方向
    private static readonly Vector3[] crossDirs = { Vector3.left, Vector3.right, Vector3.up, Vector3.down };
    private float movementSpread;//玩家移动/空中状态带来的扩散偏移
    private float crouchShrink;//玩家下蹲带来的准星缩小偏移

    private void Awake()
    {
        //记录准星中心点与基线决定的固定基础扩散，并按「基础扩散 × 扩散倍率」摆放初始准星
        Transform crossCenter = crossQuarterImgs[4].transform;//准星中心点（Line_C）
        crossCenterPos = new Vector3[crossDirs.Length];
        float baselineDegreeSum = 0f;
        for (int i = 0; i < crossDirs.Length; i++)
        {
            Transform crossLine = crossQuarterImgs[i].transform;
            Vector3 centerInParent = crossLine.parent.InverseTransformPoint(crossCenter.position);//把中心点换算到该准星线父节点的本地空间
            crossCenterPos[i] = centerInParent;
            Vector3 baselineOffset = crossLine.localPosition - centerInParent;//预制体中准星线相对中心点的基线偏移
            baselineDegreeSum += Mathf.Abs(Vector3.Dot(baselineOffset, crossDirs[i]));//取基线在对应方向上的扩散距离
        }
        baseExpandedDegree = baselineDegreeSum / crossDirs.Length;//基础扩散由准星基线控制，固定不变
        currentExpandedDegree = baseExpandedDegree;//当前扩散初始处于基础扩散水平
        float initialActualDegree = baseExpandedDegree * GetSpreadMultiplier();//实际初始扩散 = 基础扩散 × 扩散倍率
        for (int i = 0; i < crossDirs.Length; i++)
        {
            crossQuarterImgs[i].transform.localPosition = crossCenterPos[i] + crossDirs[i] * initialActualDegree;//立即按实际初始扩散摆放，避免开局过渡
        }
    }

    /// <summary>
    /// 获取当前准星内部空隙半径，即四条准星线内边缘到屏幕中心的距离（UI像素），用来计算弹道偏移
    /// </summary>
    /// <param name="isAimingFire">是否处于瞄准射击状态</param>
    /// <param name="aimingSpreadFactor">瞄准时的射击误差</param>
    public float GetCurrentSpreadPixels(bool isAimingFire, float aimingSpreadFactor)
    {
        //瞄准射击时弹道偏移按瞄准误差设置
        float displayDegree = isAimingFire
            ? aimingSpreadFactor
            : GetActualSpreadDegree();//实际扩散 = max(0, 基础扩散 + 移动扩散 - 下蹲缩小) × 扩散倍率
        if (crossQuarterImgs == null || crossQuarterImgs.Length == 0 || crossQuarterImgs[0] == null)
        {
            return Mathf.Max(0f, displayDegree);
        }

        //准星线外边缘到屏幕中心的距离就是 displayDegree，扩散半径取这个范围
        float gap = Mathf.Max(0f, displayDegree);
        float canvasScale = crossQuarterImgs[0].canvas != null ? crossQuarterImgs[0].canvas.scaleFactor : 1f;//Canvas缩放大小
        return gap * canvasScale;
    }

    /// <summary>
    /// 设置移动/空中状态带来的准星扩散偏移（由 PlayerController 调用）
    /// </summary>
    public void SetMovementSpread(float value)
    {
        movementSpread = Mathf.Max(0f, value);
    }

    /// <summary>
    /// 设置下蹲带来的准星缩小偏移（由 PlayerController 调用）
    /// </summary>
    public void SetCrouchShrink(float value)
    {
        crouchShrink = Mathf.Max(0f, value);
    }

    /// <summary>
    /// 计算准星扩散
    /// </summary>
    /// <param name="add">准星扩散程度</param>
    public void ExpandCross(float add)
    {
        currentExpandedDegree = Mathf.Clamp(currentExpandedDegree + add, baseExpandedDegree, Mathf.Max(baseExpandedDegree, maxCrossDegree));//在基础扩散上累加，受最大扩散限制；实际增量由扩散倍率换算
    }

    /// <summary>
    /// 获取扩散倍率，限制为非负；允许小于1
    /// </summary>
    private float GetSpreadMultiplier()
    {
        return Mathf.Max(0f, spreadMultiplier);
    }

    /// <summary>
    /// 获取准星实际扩散量：基础扩散与移动扩散、下蹲缩小先按基础值合成，再乘以扩散倍率 
    /// </summary>
    private float GetActualSpreadDegree()
    {
        float baseDegree = currentExpandedDegree + movementSpread - crouchShrink;//基础扩散 + 移动扩散 - 下蹲缩小
        return Mathf.Max(0f, baseDegree) * GetSpreadMultiplier();//实际扩散 = 基础扩散 × 扩散倍率，不能为负以免准星线越过中心翻转
    }

    /// <summary>
    /// 计算准星回缩
    /// </summary>
    /// <param name="speed">每秒回缩量</param>
    public void ShrinkCross(float speed)
    {
        currentExpandedDegree = Mathf.MoveTowards(currentExpandedDegree, baseExpandedDegree, speed * Time.deltaTime);//每秒按回缩量回缩，最低回到由基线决定的基础扩散
    }

    /// <summary>
    /// 更新准星平滑扩散/回缩
    /// </summary>
    /// <param name="hideCrossLines">是否隐藏四条准星线（瞄准/瞄准射击时只保留中心点）</param>
    public void UpdateCross(bool hideCrossLines)
    {
        float displayDegree = GetActualSpreadDegree();//实际扩散 = 基础扩散 × 扩散倍率（已叠加移动扩散与下蹲缩小）

        float t = 1f - Mathf.Exp(-crossExpandSmoothSpeed * Time.deltaTime);//帧率无关的平滑系数
        for (int i = 0; i < crossDirs.Length; i++)
        {
            crossQuarterImgs[i].enabled = !hideCrossLines;
            if (!CrossCenterImgOn) crossQuarterImgs[4].enabled = !hideCrossLines;
            Vector3 targetPos = crossCenterPos[i] + crossDirs[i] * displayDegree;//目标位置 = 中心点 + 方向 * 当前实际扩散量
            crossQuarterImgs[i].transform.localPosition =
                Vector3.Lerp(crossQuarterImgs[i].transform.localPosition, targetPos, t);//从当前位置到目标位置插值
        }
    }
}
