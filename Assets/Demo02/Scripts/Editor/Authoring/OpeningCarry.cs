using UnityEngine;

namespace Altaius.Demo02.UI
{
    // Single application after sampling AcademicLearner's original idle.
    // Local rotations from an offline two-link solve on the measured hierarchy.
    // Book centre (0, 1.103, .166), Euler (5, 0, -9), size (.267, .338, .038).
    public static class OpeningCarry
    {
        private readonly struct Joint
        {
            public readonly string Name;
            public readonly Quaternion Rotation;

            public Joint(string name, float x, float y, float z, float w)
            {
                Name = name;
                Rotation = new Quaternion(x, y, z, w);
            }
        }

        // Original parent order. Left fingertips fan across the
        // lower edge. Right fingers wrap around the opposite vertical edge.
        private static readonly Joint[] Grip =
        {
            new Joint("LeftShoulder", -0.69990211f, 0.23243290f, 0.59877271f, 0.31238314f),
            new Joint("LeftArm", -0.07836281f, -0.87500672f, 0.11904262f, 0.46265686f),
            new Joint("LeftForeArm", 0.64492771f, -0.11036326f, -0.36947194f, 0.65983232f),
            new Joint("LeftHand", 0.28145200f, 0.02626783f, 0.47597310f, 0.83279312f),
            new Joint("LeftIndex1", -0.14786193f, 0.85905971f, 0.33866690f, 0.35420051f),
            new Joint("LeftIndex2", -0.04612217f, -0.01269142f, 0.02309051f, 0.99858825f),
            new Joint("LeftIndex3", 0.01549776f, -0.19536864f, 0.05421534f, 0.97910756f),
            new Joint("LeftLittle1", -0.04787189f, 0.82440697f, 0.32931296f, 0.45783666f),
            new Joint("LeftLittle2", -0.12415830f, 0.00330961f, 0.00183967f, 0.99225520f),
            new Joint("LeftLittle3", -0.17878591f, -0.07405165f, 0.02384063f, 0.98080761f),
            new Joint("LeftMiddle1", -0.05332206f, 0.82475266f, 0.38132868f, 0.41415968f),
            new Joint("LeftMiddle2", -0.04927369f, 0.13226444f, -0.00343585f, 0.98998304f),
            new Joint("LeftMiddle3", -0.00829509f, -0.24561686f, 0.00319498f, 0.96932623f),
            new Joint("LeftRing1", -0.00483919f, 0.82123817f, 0.34945971f, 0.45102367f),
            new Joint("LeftRing2", -0.05110328f, 0.10393886f, -0.01114353f, 0.99320743f),
            new Joint("LeftRing3", -0.04019057f, -0.20133856f, -0.00102539f, 0.97869630f),
            new Joint("LeftThumb1", 0.19858319f, 0.77512215f, 0.21141516f, 0.56129671f),
            new Joint("LeftThumb2", -0.03148153f, 0.26332359f, -0.11758420f, 0.95699715f),
            new Joint("LeftThumb3", -0.00726600f, -0.14403334f, -0.09083204f, 0.98536853f),
            new Joint("RightShoulder", -0.38812483f, -0.38344735f, -0.81148915f, 0.20931463f),
            new Joint("RightArm", 0.12898519f, 0.88501807f, -0.12532045f, 0.42941894f),
            new Joint("RightForeArm", 0.75000048f, -0.22986687f, 0.01981135f, 0.61989355f),
            new Joint("RightHand", 0.29174465f, 0.04429827f, -0.29733105f, 0.90802917f),
            new Joint("RightIndex1", -0.15540155f, -0.86055752f, -0.19509279f, 0.44410574f),
            new Joint("RightIndex2", -0.28649053f, -0.12190187f, 0.04911668f, 0.94902616f),
            new Joint("RightIndex3", -0.22222148f, 0.24643109f, -0.02452497f, 0.94302060f),
            new Joint("RightLittle1", 0.00556185f, -0.83807501f, -0.20352285f, 0.50614009f),
            new Joint("RightLittle2", -0.20374652f, -0.12553114f, -0.02145606f, 0.97070538f),
            new Joint("RightLittle3", -0.28720674f, 0.12912438f, -0.04582902f, 0.94801840f),
            new Joint("RightMiddle1", -0.16556752f, -0.85339824f, -0.26318945f, 0.41836606f),
            new Joint("RightMiddle2", -0.28733940f, -0.05407268f, -0.00511561f, 0.95628764f),
            new Joint("RightMiddle3", -0.22635147f, 0.10790269f, -0.00170272f, 0.96804913f),
            new Joint("RightRing1", -0.09697604f, -0.84518912f, -0.28780103f, 0.43979718f),
            new Joint("RightRing2", -0.29084127f, -0.14274037f, 0.01452009f, 0.94595228f),
            new Joint("RightRing3", -0.20162843f, 0.27090193f, -0.03938381f, 0.94042918f),
            new Joint("RightThumb1", 0.08668843f, -0.81754400f, -0.08078363f, 0.56354319f),
            new Joint("RightThumb2", -0.01719465f, -0.16640929f, 0.08697426f, 0.98206302f),
            new Joint("RightThumb3", 0.05707874f, 0.00709817f, 0.12489819f, 0.99050092f),
        };

        public static void Apply(Transform root, Transform book)
        {
            if (root == null || book == null || !book.IsChildOf(root)) return;

            // Resolve the full chain before posing so a different skeleton
            // or an incomplete authoring hierarchy cannot get a partial grip.
            var joints = new Transform[Grip.Length];
            var spine = root.Find("AcademicLearner_Root/AcademicLearner_EditableRig/Hips/Spine02/Spine01/Spine");
            if (spine == null) return;
            for (int i = 0; i < Grip.Length; i++)
            {
                int slot = i % 19;
                Transform parent = slot == 0 ? spine :
                    (slot >= 4 && (slot - 4) % 3 == 0 ? joints[i - slot + 3] : joints[i - 1]);
                joints[i] = parent.Find(Grip[i].Name);
                if (joints[i] == null) return;
            }
            for (int i = 0; i < Grip.Length; i++)
                joints[i].localRotation = Grip[i].Rotation;
        }
    }
}
