using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class BackroomsCameraClamp : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private Transform cameraTransform;

    [Header("Защита")]
    [SerializeField] private float cameraSkin = 0.25f;
    [SerializeField] private float pushOutDistance = 0.6f;
    [SerializeField] private LayerMask solidMask = ~0;

    private CharacterController controller;
    private Vector3 defaultCamLocalPos;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        // Надёжные значения, чтобы тело не проходило сквозь тонкие стены.
        if (controller.skinWidth < 0.03f)
            controller.skinWidth = 0.05f;
        if (controller.radius < 0.25f)
            controller.radius = 0.3f;

        if (cameraTransform == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null) cameraTransform = cam.transform;
        }

        if (cameraTransform != null)
            defaultCamLocalPos = cameraTransform.localPosition;
    }

    private void LateUpdate()
    {
        PushOutOfWalls();
        ClampCamera();
    }

    // Если тело оказалось внутри стены (например после телепорта
    // или подгрузки чанка), выталкиваем его в ближайшую свободную сторону.
    private void PushOutOfWalls()
    {
        Vector3 center = transform.position + controller.center;
        float radius = controller.radius;

        if (!Physics.CheckSphere(center, radius * 0.6f,
        solidMask, QueryTriggerInteraction.Ignore))
            return;

        Vector3[] dirs =
        {
Vector3.forward, Vector3.back,
Vector3.left, Vector3.right
};

        foreach (Vector3 dir in dirs)
        {
            Vector3 probe = center + dir * pushOutDistance;

            if (!Physics.CheckSphere(probe, radius * 0.6f,
            solidMask, QueryTriggerInteraction.Ignore))
            {
                controller.enabled = false;
                transform.position += dir * pushOutDistance;
                controller.enabled = true;
                return;
            }
        }
    }

    // Не даём камере «проткнуть» стену или потолок:
    // если перед камерой стена ближе cameraSkin, подвигаем её назад/вниз.
    private void ClampCamera()
    {
        if (cameraTransform == null)
            return;

        Vector3 head = transform.position +
        Vector3.up * (controller.height * 0.5f);

        // Проверка вверх (потолок).
        if (Physics.Raycast(head, Vector3.up, out RaycastHit upHit,
        cameraSkin + 0.4f, solidMask,
        QueryTriggerInteraction.Ignore))
        {
            float maxY = upHit.point.y - cameraSkin;
            Vector3 world = cameraTransform.position;
            if (world.y > maxY)
            {
                world.y = maxY;
                cameraTransform.position = world;
            }
        }

        // Проверка по направлению взгляда (стена перед носом).
        Vector3 look = cameraTransform.forward;
        if (Physics.Raycast(cameraTransform.position, look,
        out RaycastHit fwdHit, cameraSkin, solidMask,
        QueryTriggerInteraction.Ignore))
        {
            cameraTransform.position =
            fwdHit.point - look * cameraSkin;
        }
    }
}