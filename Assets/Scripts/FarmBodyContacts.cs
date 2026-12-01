using UnityEngine;

namespace WheatHarvest
{
    internal sealed class FarmBodyContacts : MonoBehaviour
    {
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            Rigidbody body = hit.rigidbody;
            if (body == null || body.isKinematic || hit.moveDirection.y < -.35f)
                return;
            Vector3 push = Vector3.ProjectOnPlane(hit.moveDirection, Vector3.up);
            if (push.sqrMagnitude > .15f && body.linearVelocity.sqrMagnitude < 2.5f)
                body.AddForceAtPosition(push * .92f, hit.point, ForceMode.Acceleration);
        }
    }
}
