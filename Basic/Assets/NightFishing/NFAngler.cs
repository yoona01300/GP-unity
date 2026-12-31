using UnityEngine;

namespace NightFishing
{
    // 기본 블럭 50개 이상으로 만든 낚시꾼 캐릭터 (발 위치가 원점, 오른쪽을 봅니다)
    public class NFAngler
    {
        public readonly Transform root, torso, head, arm, mouth, tip;
        private readonly Transform _eyes;
        private readonly Transform[] _rod;
        private readonly Vector3 _home;

        // 코드에서 바꾸는 목표 자세
        public float armAngle = -20f, rodAngle = 55f, lean, bend, smile;

        public NFAngler(Transform parent, Vector3 pos, int rodLevel)
        {
            var sq = NFArt.Square; var ci = NFArt.Circle; var tri = NFArt.Triangle;
            _home = pos;
            root = NFArt.Group(parent, "Angler", pos.x, pos.y);

            // 다리와 장화
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.22f : 0.24f;
                int o = 10 + i;
                Put(root, sq, "27364F", x, 0.55f, 0.32f, 0.75f, o);
                Put(root, sq, "3B4C6B", x + 0.02f, 0.55f, 0.18f, 0.18f, o + 2);
                Put(root, sq, "E0A526", x, 0.19f, 0.36f, 0.34f, o + 2);
                Put(root, ci, "E0A526", x + 0.14f, 0.1f, 0.34f, 0.2f, o + 3);
                Put(root, sq, "5A4310", x + 0.07f, 0.02f, 0.52f, 0.08f, o + 4);
            }

            // 몸통
            torso = NFArt.Group(root, "Torso", 0, 0.9f);
            Put(torso, sq, "7A4A2A", -0.48f, 0.5f, 0.3f, 0.68f, 16);   // 배낭
            Put(torso, ci, "7A4A2A", -0.48f, 0.84f, 0.32f, 0.22f, 17);
            Put(torso, sq, "C28B55", -0.52f, 0.38f, 0.2f, 0.22f, 18);
            Put(torso, ci, "4E8FA8", -0.46f, 0.96f, 0.44f, 0.16f, 19); // 말아둔 담요
            Put(torso, sq, "E8B93A", 0, 0.45f, 0.8f, 0.9f, 20);        // 코트
            Put(torso, ci, "E8B93A", 0, 0.86f, 0.8f, 0.34f, 20);
            Put(torso, sq, "C79724", -0.28f, 0.45f, 0.22f, 0.9f, 21);
            Put(torso, sq, "F3D06A", 0.14f, 0.45f, 0.06f, 0.82f, 22);
            Put(torso, sq, "3A2A20", 0, 0.14f, 0.82f, 0.12f, 23);      // 허리띠
            Put(torso, sq, "FFD966", 0.14f, 0.14f, 0.16f, 0.14f, 24);
            for (int i = 0; i < 3; i++) Put(torso, ci, "5A4310", 0.22f, 0.34f + i * 0.2f, 0.08f, 0.08f, 24);
            Put(torso, sq, "C79724", -0.06f, 0.34f, 0.24f, 0.2f, 23);  // 주머니
            Put(torso, sq, "A97E18", -0.06f, 0.45f, 0.26f, 0.06f, 24);
            Put(torso, tri, "F3D06A", -0.1f, 0.89f, 0.3f, 0.24f, 25, 200);
            Put(torso, tri, "F3D06A", 0.3f, 0.89f, 0.3f, 0.24f, 25, 160);
            Put(torso, ci, "D9534F", 0.06f, 0.97f, 0.58f, 0.22f, 26);  // 목도리
            Put(torso, sq, "B83C3A", -0.2f, 0.78f, 0.14f, 0.38f, 27, -20);

            // 머리
            head = NFArt.Group(torso, "Head", 0.04f, 1.05f);
            Put(head, ci, "4A2E1F", -0.08f, 0.36f, 0.76f, 0.72f, 28);  // 뒷머리
            Put(head, sq, "E5AD86", 0, 0.06f, 0.2f, 0.18f, 29);        // 목
            Put(head, ci, "F7C8A0", 0.03f, 0.34f, 0.66f, 0.64f, 30);   // 얼굴
            Put(head, ci, "F7C8A0", -0.22f, 0.3f, 0.14f, 0.18f, 32);   // 귀
            Put(head, ci, "E5AD86", -0.22f, 0.3f, 0.07f, 0.09f, 33);
            Put(head, ci, "FF9C94", 0.08f, 0.23f, 0.15f, 0.09f, 32);   // 볼
            Put(head, ci, "FF9C94", 0.32f, 0.23f, 0.08f, 0.09f, 32);
            Put(head, ci, "F7C8A0", 0.36f, 0.32f, 0.12f, 0.1f, 33);    // 코
            _eyes = NFArt.Group(head, "Eyes", 0, 0.39f);
            foreach (float x in new[] { 0.09f, 0.27f })
            {
                Put(_eyes, ci, "1E1A2B", x, 0, 0.09f, 0.12f, 34);
                Put(_eyes, ci, "FFFFFF", x + 0.015f, 0.025f, 0.035f, 0.035f, 35);
                Put(head, sq, "4A2E1F", x, 0.49f, 0.12f, 0.03f, 34);   // 눈썹
            }
            mouth = Put(head, ci, "9B3B3B", 0.22f, 0.15f, 0.14f, 0.04f, 34).transform;
            Put(head, tri, "4A2E1F", -0.04f, 0.53f, 0.3f, 0.2f, 35, 165);  // 앞머리
            Put(head, tri, "4A2E1F", 0.14f, 0.54f, 0.26f, 0.18f, 35, 195);
            Put(head, sq, "4A2E1F", -0.29f, 0.45f, 0.1f, 0.26f, 35);
            Put(head, ci, "2F6B73", 0.03f, 0.68f, 0.62f, 0.44f, 36);   // 모자
            Put(head, sq, "2F6B73", 0.03f, 0.64f, 0.62f, 0.16f, 36);
            Put(head, sq, "F4F1EA", 0.03f, 0.63f, 0.63f, 0.08f, 37);
            Put(head, ci, "245960", 0.05f, 0.56f, 0.98f, 0.14f, 38);
            Put(head, tri, "FF8C42", -0.2f, 0.83f, 0.11f, 0.32f, 39, 30);
            Put(head, ci, "FFF2A8", 0.2f, 0.68f, 0.11f, 0.11f, 39);    // 모자 배지

            // 뒤쪽 팔
            Put(torso, sq, "B98A1F", 0.33f, 0.52f, 0.5f, 0.2f, 15, -12);
            Put(torso, ci, "E5AD86", 0.62f, 0.45f, 0.18f, 0.18f, 15);

            // 앞쪽 팔과 낚싯대
            arm = NFArt.Group(torso, "Arm", 0.06f, 0.72f);
            Put(arm, ci, "D9A82E", 0, 0, 0.32f, 0.32f, 42);
            Put(arm, sq, "D9A82E", 0.24f, 0, 0.46f, 0.24f, 43);
            Put(arm, sq, "E8B93A", 0.55f, 0, 0.34f, 0.2f, 44);
            Put(arm, sq, "F3D06A", 0.72f, 0, 0.08f, 0.23f, 45);
            Put(arm, ci, "F7C8A0", 0.84f, 0, 0.22f, 0.2f, 50);
            Put(arm, ci, "E5AD86", 0.87f, 0.08f, 0.1f, 0.09f, 51);
            Transform hand = NFArt.Group(arm, "Hand", 0.84f, 0);
            _rod = NFArt.Rod(hand, rodLevel, 46, out tip);
            Pose(1f);
        }

        private static SpriteRenderer Put(Transform p, Sprite s, string hex, float x, float y, float w, float h, int order, float angle = 0)
            => NFArt.Block(p, s, NFArt.Hex(hex), x, y, w, h, order, angle);

        public void Tick(float time, float dt) => Pose(dt * 9f, time);

        private void Pose(float k, float time = 0f)
        {
            float breathe = Mathf.Sin(time * 1.8f);
            arm.localRotation = Quaternion.Slerp(arm.localRotation, Quaternion.Euler(0, 0, armAngle - lean + breathe * 1.5f), k);
            torso.localRotation = Quaternion.Slerp(torso.localRotation, Quaternion.Euler(0, 0, lean), k);
            torso.localScale = new Vector3(1, 1 + breathe * 0.012f, 1);
            head.localRotation = Quaternion.Euler(0, 0, -lean * 0.4f + Mathf.Sin(time * 0.9f) * 2.5f);
            _rod[0].localRotation = Quaternion.Slerp(_rod[0].localRotation, Quaternion.Euler(0, 0, rodAngle - armAngle), k);
            for (int i = 1; i < _rod.Length; i++)
                _rod[i].localRotation = Quaternion.Slerp(_rod[i].localRotation, Quaternion.Euler(0, 0, -bend * i), k);

            bool blink = time % 3.6f > 3.45f;
            _eyes.localScale = new Vector3(1, blink || smile > 0.5f ? 0.25f : 1f, 1);
            mouth.localScale = new Vector3(0.14f, smile > 0.5f ? 0.13f : 0.04f, 1);
            root.localPosition = _home + new Vector3(0, smile > 0.5f ? Mathf.Abs(Mathf.Sin(time * 9f)) * 0.18f : 0f, 0);
        }
    }
}
