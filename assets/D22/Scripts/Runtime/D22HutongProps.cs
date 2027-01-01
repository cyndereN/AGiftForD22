using UnityEngine;

namespace D22
{
    public sealed class D22HutongProps : MonoBehaviour
    {
        bool seated;

        public void Show()
        {
            gameObject.SetActive(true);
            // A wall-mounted stone should sit below eye height and leave the
            // path to the bench clear. The OBJ pivot is below its visible face.
            var stone = transform.Find("Whetstone");
            if (!stone) return;
            var model = stone.GetComponentInChildren<MeshRenderer>(true);
            if (!model) return;
            stone.localScale = Vector3.one*.55f;
            stone.position += new Vector3(1.72f,1.12f,12.5f) - model.bounds.center;
        }

        void OnEnable() => seated = false;

        void LateUpdate()
        {
            if (seated) return;
            seated = true;
            SeatCricket();
        }

        void SeatCricket()
        {
            var cricket = transform.Find("Cricket");
            if (!cricket) return;
            var hits = Physics.RaycastAll(new Vector3(cricket.position.x, 40f, cricket.position.z), Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore);
            float startY = cricket.position.y;
            float ground = startY;
            float best = float.MaxValue;
            bool found = false;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].normal.y < .65f) continue;
                if (hits[i].transform && hits[i].transform.IsChildOf(transform)) continue;
                float dy = startY - hits[i].point.y;
                if (dy < -.05f) continue;
                if (dy >= best) continue;
                best = dy;
                ground = hits[i].point.y;
                found = true;
            }
            if (!found) return;
            var model = cricket.GetComponentInChildren<MeshRenderer>(true);
            if (!model)
            {
                cricket.position = new Vector3(cricket.position.x, ground, cricket.position.z);
                return;
            }
            cricket.position += Vector3.up * (ground - model.bounds.min.y + .02f);
        }
    }
}
