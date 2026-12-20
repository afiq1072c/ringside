// GENERATED from the same source as Resources/Ringside/{Poses,Moves}/*.json (embedded fallback).
// Used when Resources are missing or a JSON file fails to parse. Edit the JSON for tuning;
// keep this in sync when changing hit frames (tests check both against MoveCatalog).
using Ringside.Sim;

namespace Ringside.Animation
{
    public static class DefaultAnimationData
    {
        public static string PosesFor(Archetype a)
        {
            switch (a)
            {
                case Archetype.Powerhouse: return Powerhouse;
                case Archetype.Technician: return Technician;
                case Archetype.HighFlyer: return HighFlyer;
                default: return Showman;
            }
        }

        public const string Powerhouse = @"{
  ""archetype"": ""Powerhouse"",
  ""poses"": {
    ""idle"": {
      ""head"": [0.181, 2.357, -8, 0.95, 0.95],
      ""torso"": [0.0, 1.07, -8, 1.18, 1.0],
      ""armL"": [-0.431, 2.241, 28],
      ""armR"": [0.737, 2.077, 43],
      ""legL"": [-0.257, 1.106, -13.412],
      ""legR"": [0.257, 1.034, 13.412]
    },
    ""windup"": {
      ""head"": [-0.376, 2.27, 18, 0.95, 0.95],
      ""torso"": [-0.15, 0.99, 10, 1.18, 1.0],
      ""armL"": [-0.922, 1.971, 40],
      ""armR"": [0.24, 2.176, -70],
      ""legL"": [-0.406, 0.945, -25.842],
      ""legR"": [0.106, 1.035, 25.842]
    },
    ""strike"": {
      ""head"": [0.787, 2.195, -30, 0.95, 0.95],
      ""torso"": [0.3, 0.99, -22, 1.18, 1.0],
      ""armL"": [0.165, 2.231, -35],
      ""armR"": [1.259, 1.789, 95],
      ""legL"": [0.059, 1.087, -30],
      ""legR"": [0.541, 0.893, 30]
    },
    ""kick"": {
      ""head"": [-0.314, 2.381, 19, 0.95, 0.95],
      ""torso"": [0.0, 1.12, 14, 1.18, 1.0],
      ""armL"": [-0.839, 2.045, -40],
      ""armR"": [0.306, 2.33, 40],
      ""legL"": [-0.252, 1.057, -5],
      ""legR"": [0.252, 1.183, 100]
    },
    ""aerial"": {
      ""head"": [-0.978, 2.649, 85, 0.95, 0.95],
      ""torso"": [0.2, 2.1, 65, 1.18, 1.0],
      ""armL"": [-1.046, 2.03, 150],
      ""armR"": [-0.548, 3.1, 130],
      ""legL"": [0.09, 1.865, 95],
      ""legR"": [0.31, 2.335, 105]
    },
    ""hit-react"": {
      ""head"": [-0.729, 2.238, 49, 0.95, 0.95],
      ""torso"": [-0.2, 1.05, 24, 1.18, 1.0],
      ""armL"": [-1.186, 1.815, -40],
      ""armR"": [-0.108, 2.295, -20],
      ""legL"": [-0.437, 0.944, -17.341],
      ""legR"": [0.037, 1.156, 25]
    },
    ""stagger"": {
      ""head"": [-0.236, 2.243, 16, 0.95, 0.95],
      ""torso"": [-0.1, 0.95, 6, 1.18, 1.0],
      ""armL"": [-0.802, 1.982, 25],
      ""armR"": [0.372, 2.106, -10],
      ""legL"": [-0.358, 0.923, -30.273],
      ""legR"": [0.158, 0.977, 30.273]
    },
    ""grapple-start"": {
      ""head"": [0.695, 2.192, -25, 0.95, 0.95],
      ""torso"": [0.25, 0.97, -20, 1.18, 1.0],
      ""armL"": [0.072, 2.205, 80],
      ""armR"": [1.181, 1.802, 100],
      ""legL"": [0.006, 1.059, -28.138],
      ""legR"": [0.494, 0.881, 28.138]
    },
    ""grapple-hold"": {
      ""head"": [-0.031, 2.287, 13, 0.95, 0.95],
      ""torso"": [0.15, 1.0, 8, 1.18, 1.0],
      ""armL"": [-0.587, 2.007, 160],
      ""armR"": [0.581, 2.171, 170],
      ""legL"": [-0.107, 0.964, -24.62],
      ""legR"": [0.407, 1.036, 24.62]
    },
    ""thrown"": {
      ""head"": [-0.65, 1.374, 170, 0.95, 0.95],
      ""torso"": [0.0, 2.5, 150, 1.18, 1.0],
      ""armL"": [-0.039, 1.252, 200],
      ""armR"": [-1.061, 1.842, 160],
      ""legL"": [0.225, 2.37, 170],
      ""legR"": [-0.225, 2.63, 190]
    },
    ""down"": {
      ""head"": [-0.7, 0.3, 95, 0.95, 0.95],
      ""torso"": [0.6, 0.3, 90, 1.18, 1.0],
      ""armL"": [-0.5, -0.29, 70],
      ""armR"": [-0.5, 0.89, 110],
      ""legL"": [0.6, 0.04, 85],
      ""legR"": [0.6, 0.56, 95]
    },
    ""get-up"": {
      ""head"": [0.27, 2.072, -17, 0.95, 0.95],
      ""torso"": [0.0, 0.8, -12, 1.18, 1.0],
      ""armL"": [-0.348, 1.999, 40],
      ""armR"": [0.806, 1.753, 60],
      ""legL"": [-0.254, 0.854, -55],
      ""legR"": [0.254, 0.746, 45]
    },
    ""celebrate"": {
      ""head"": [0.0, 2.39, 12, 0.95, 0.95],
      ""torso"": [0.0, 1.09, 0, 1.18, 1.0],
      ""armL"": [-0.59, 2.19, 200],
      ""armR"": [0.59, 2.19, 160],
      ""legL"": [-0.26, 1.09, -14],
      ""legR"": [0.26, 1.09, 14]
    },
    ""taunt"": {
      ""head"": [-0.095, 2.432, 19, 0.95, 0.95],
      ""torso"": [0.0, 1.07, 4, 1.239, 1.05],
      ""armL"": [-0.699, 2.179, -25],
      ""armR"": [0.537, 2.265, 150],
      ""legL"": [-0.272, 1.051, -13.412],
      ""legR"": [0.272, 1.089, 16]
    }
  }
}
";

        public const string Technician = @"{
  ""archetype"": ""Technician"",
  ""poses"": {
    ""idle"": {
      ""head"": [0.091, 2.397, -4, 1.0, 1.0],
      ""torso"": [0.0, 1.1, -4, 1.0, 1.0],
      ""armL"": [-0.342, 2.227, 32],
      ""armR"": [0.496, 2.168, 47],
      ""legL"": [-0.219, 1.115, -10],
      ""legR"": [0.219, 1.085, 12]
    },
    ""windup"": {
      ""head"": [-0.464, 2.281, 22, 1.0, 1.0],
      ""torso"": [-0.15, 1.02, 14, 1.0, 1.0],
      ""armL"": [-0.824, 1.986, 40],
      ""armR"": [-0.009, 2.189, -70],
      ""legL"": [-0.363, 0.967, -21.986],
      ""legR"": [0.063, 1.073, 21.986]
    },
    ""strike"": {
      ""head"": [0.702, 2.256, -26, 1.0, 1.0],
      ""torso"": [0.3, 1.02, -18, 1.0, 1.0],
      ""armL"": [0.24, 2.196, -35],
      ""armR"": [1.039, 1.936, 95],
      ""legL"": [0.091, 1.088, -30],
      ""legR"": [0.509, 0.952, 30]
    },
    ""kick"": {
      ""head"": [-0.314, 2.381, 19, 1.0, 1.0],
      ""torso"": [0.0, 1.12, 14, 1.0, 1.0],
      ""armL"": [-0.674, 2.086, -40],
      ""armR"": [0.141, 2.289, 40],
      ""legL"": [-0.213, 1.067, -5],
      ""legR"": [0.213, 1.173, 100]
    },
    ""aerial"": {
      ""head"": [-0.978, 2.649, 85, 1.0, 1.0],
      ""torso"": [0.2, 2.1, 65, 1.0, 1.0],
      ""armL"": [-0.974, 2.184, 150],
      ""armR"": [-0.619, 2.946, 130],
      ""legL"": [0.107, 1.901, 95],
      ""legR"": [0.293, 2.299, 105]
    },
    ""hit-react"": {
      ""head"": [-0.729, 2.238, 49, 1.0, 1.0],
      ""torso"": [-0.2, 1.05, 24, 1.0, 1.0],
      ""armL"": [-1.031, 1.884, -40],
      ""armR"": [-0.264, 2.226, -20],
      ""legL"": [-0.401, 0.961, -17.341],
      ""legR"": [0.001, 1.139, 25]
    },
    ""stagger"": {
      ""head"": [-0.326, 2.26, 20, 1.0, 1.0],
      ""torso"": [-0.1, 0.98, 10, 1.0, 1.0],
      ""armL"": [-0.705, 1.99, 25],
      ""armR"": [0.123, 2.136, -10],
      ""legL"": [-0.317, 0.942, -27.012],
      ""legR"": [0.117, 1.018, 27.012]
    },
    ""grapple-start"": {
      ""head"": [0.608, 2.25, -21, 1.0, 1.0],
      ""torso"": [0.25, 1.0, -16, 1.0, 1.0],
      ""armL"": [0.149, 2.173, 80],
      ""armR"": [0.957, 1.942, 100],
      ""legL"": [0.039, 1.061, -25],
      ""legR"": [0.461, 0.939, 25]
    },
    ""grapple-hold"": {
      ""head"": [-0.031, 2.287, 13, 1.0, 1.0],
      ""torso"": [0.15, 1.0, 8, 1.0, 1.0],
      ""armL"": [-0.419, 2.031, 160],
      ""armR"": [0.413, 2.148, 170],
      ""legL"": [-0.068, 0.969, -24.62],
      ""legR"": [0.368, 1.031, 24.62]
    },
    ""thrown"": {
      ""head"": [-0.65, 1.374, 170, 1.0, 1.0],
      ""torso"": [0.0, 2.5, 150, 1.0, 1.0],
      ""armL"": [-0.186, 1.337, 200],
      ""armR"": [-0.914, 1.757, 160],
      ""legL"": [0.191, 2.39, 170],
      ""legR"": [-0.191, 2.61, 190]
    },
    ""down"": {
      ""head"": [-0.7, 0.3, 95, 1.0, 1.0],
      ""torso"": [0.6, 0.3, 90, 1.0, 1.0],
      ""armL"": [-0.5, -0.12, 70],
      ""armR"": [-0.5, 0.72, 110],
      ""legL"": [0.6, 0.08, 85],
      ""legR"": [0.6, 0.52, 95]
    },
    ""get-up"": {
      ""head"": [0.27, 2.072, -17, 1.0, 1.0],
      ""torso"": [0.0, 0.8, -12, 1.0, 1.0],
      ""armL"": [-0.182, 1.963, 40],
      ""armR"": [0.64, 1.789, 60],
      ""legL"": [-0.215, 0.846, -55],
      ""legR"": [0.215, 0.754, 45]
    },
    ""celebrate"": {
      ""head"": [-0.091, 2.417, 16, 1.0, 1.0],
      ""torso"": [0.0, 1.12, 4, 1.0, 1.0],
      ""armL"": [-0.496, 2.188, 200],
      ""armR"": [0.342, 2.247, 160],
      ""legL"": [-0.219, 1.105, -14],
      ""legR"": [0.219, 1.135, 14]
    },
    ""taunt"": {
      ""head"": [-0.19, 2.452, 23, 1.0, 1.0],
      ""torso"": [0.0, 1.1, 8, 1.05, 1.05],
      ""armL"": [-0.597, 2.182, -25],
      ""armR"": [0.276, 2.305, 150],
      ""legL"": [-0.229, 1.068, -12],
      ""legR"": [0.229, 1.132, 16]
    }
  }
}
";

        public const string HighFlyer = @"{
  ""archetype"": ""HighFlyer"",
  ""poses"": {
    ""idle"": {
      ""head"": [0.219, 2.282, -10, 1.05, 1.05],
      ""torso"": [0.0, 1.04, -10, 0.9, 0.97],
      ""armL"": [-0.152, 2.15, 20],
      ""armR"": [0.522, 2.031, 35],
      ""legL"": [-0.195, 1.074, -19.011],
      ""legR"": [0.195, 1.006, 19.011]
    },
    ""windup"": {
      ""head"": [-0.325, 2.209, 16, 1.05, 1.05],
      ""torso"": [-0.15, 0.96, 8, 0.9, 0.97],
      ""armL"": [-0.637, 1.969, 40],
      ""armR"": [0.04, 2.064, -70],
      ""legL"": [-0.346, 0.932, -29.223],
      ""legR"": [0.046, 0.988, 29.223]
    },
    ""strike"": {
      ""head"": [0.813, 2.112, -32, 1.05, 1.05],
      ""torso"": [0.3, 0.96, -24, 0.9, 0.97],
      ""armL"": [0.422, 2.074, -35],
      ""armR"": [1.046, 1.796, 95],
      ""legL"": [0.119, 1.041, -30],
      ""legR"": [0.481, 0.879, 30]
    },
    ""kick"": {
      ""head"": [-0.305, 2.344, 19, 1.05, 1.05],
      ""torso"": [0.0, 1.12, 14, 0.9, 0.97],
      ""armL"": [-0.59, 2.073, -40],
      ""armR"": [0.074, 2.238, 40],
      ""legL"": [-0.192, 1.072, -5],
      ""legR"": [0.192, 1.168, 100]
    },
    ""aerial"": {
      ""head"": [-0.943, 2.633, 85, 1.05, 1.05],
      ""torso"": [0.2, 2.1, 65, 0.9, 0.97],
      ""armL"": [-0.912, 2.241, 150],
      ""armR"": [-0.622, 2.861, 130],
      ""legL"": [0.116, 1.921, 95],
      ""legR"": [0.284, 2.279, 105]
    },
    ""hit-react"": {
      ""head"": [-0.713, 2.202, 49, 1.05, 1.05],
      ""torso"": [-0.2, 1.05, 24, 0.9, 0.97],
      ""armL"": [-0.946, 1.886, -40],
      ""armR"": [-0.322, 2.164, -20],
      ""legL"": [-0.381, 0.969, -17.341],
      ""legR"": [-0.019, 1.131, 25]
    },
    ""stagger"": {
      ""head"": [-0.188, 2.178, 14, 1.05, 1.05],
      ""torso"": [-0.1, 0.92, 4, 0.9, 0.97],
      ""armL"": [-0.516, 1.961, 25],
      ""armR"": [0.167, 2.008, -10],
      ""legL"": [-0.298, 0.906, -33.242],
      ""legR"": [0.098, 0.934, 33.242]
    },
    ""grapple-start"": {
      ""head"": [0.722, 2.109, -27, 1.05, 1.05],
      ""torso"": [0.25, 0.94, -22, 0.9, 0.97],
      ""armL"": [0.333, 2.057, 80],
      ""armR"": [0.967, 1.801, 100],
      ""legL"": [0.066, 1.014, -31.29],
      ""legR"": [0.434, 0.866, 31.29]
    },
    ""grapple-hold"": {
      ""head"": [-0.025, 2.249, 13, 1.05, 1.05],
      ""torso"": [0.15, 1.0, 8, 0.9, 0.97],
      ""armL"": [-0.337, 2.009, 160],
      ""armR"": [0.34, 2.104, 170],
      ""legL"": [-0.046, 0.972, -24.62],
      ""legR"": [0.346, 1.028, 24.62]
    },
    ""thrown"": {
      ""head"": [-0.63, 1.408, 170, 1.05, 1.05],
      ""torso"": [0.0, 2.5, 150, 0.9, 0.97],
      ""armL"": [-0.237, 1.405, 200],
      ""armR"": [-0.83, 1.747, 160],
      ""legL"": [0.171, 2.401, 170],
      ""legR"": [-0.171, 2.599, 190]
    },
    ""down"": {
      ""head"": [-0.661, 0.3, 95, 1.05, 1.05],
      ""torso"": [0.6, 0.3, 90, 0.9, 0.97],
      ""armL"": [-0.467, -0.042, 70],
      ""armR"": [-0.467, 0.642, 110],
      ""legL"": [0.6, 0.102, 85],
      ""legR"": [0.6, 0.498, 95]
    },
    ""get-up"": {
      ""head"": [0.262, 2.033, -17, 1.05, 1.05],
      ""torso"": [0.0, 0.8, -12, 0.9, 0.97],
      ""armL"": [-0.113, 1.915, 40],
      ""armR"": [0.556, 1.773, 60],
      ""legL"": [-0.194, 0.841, -55],
      ""legR"": [0.194, 0.759, 45]
    },
    ""celebrate"": {
      ""head"": [0.044, 2.32, 10, 1.05, 1.05],
      ""torso"": [0.0, 1.06, -2, 0.9, 0.97],
      ""armL"": [-0.305, 2.138, 200],
      ""armR"": [0.379, 2.114, 160],
      ""legL"": [-0.198, 1.067, -15.499],
      ""legR"": [0.198, 1.053, 15.499]
    },
    ""taunt"": {
      ""head"": [-0.046, 2.363, 17, 1.05, 1.05],
      ""torso"": [0.0, 1.04, 2, 0.945, 1.018],
      ""armL"": [-0.398, 2.147, -25],
      ""armR"": [0.32, 2.172, 150],
      ""legL"": [-0.208, 1.033, -19.011],
      ""legR"": [0.208, 1.047, 19.011]
    }
  }
}
";

        public const string Showman = @"{
  ""archetype"": ""Showman"",
  ""poses"": {
    ""idle"": {
      ""head"": [-0.048, 2.464, 2, 1.0, 1.0],
      ""torso"": [0.0, 1.1, 2, 1.06, 1.05],
      ""armL"": [-0.506, 2.238, 14],
      ""armR"": [0.426, 2.271, 29],
      ""legL"": [-0.233, 1.092, -10],
      ""legR"": [0.233, 1.108, 12]
    },
    ""windup"": {
      ""head"": [-0.617, 2.303, 28, 1.0, 1.0],
      ""torso"": [-0.15, 1.02, 20, 1.06, 1.05],
      ""armL"": [-0.983, 1.946, 40],
      ""armR"": [-0.107, 2.265, -70],
      ""legL"": [-0.369, 0.94, -21.986],
      ""legR"": [0.069, 1.1, 21.986]
    },
    ""strike"": {
      ""head"": [0.584, 2.355, -20, 1.0, 1.0],
      ""torso"": [0.3, 1.02, -12, 1.06, 1.05],
      ""armL"": [0.084, 2.247, -35],
      ""armR"": [0.996, 2.053, 95],
      ""legL"": [0.072, 1.068, -30],
      ""legR"": [0.528, 0.972, 30]
    },
    ""kick"": {
      ""head"": [-0.33, 2.444, 19, 1.0, 1.0],
      ""torso"": [0.0, 1.12, 14, 1.06, 1.05],
      ""armL"": [-0.732, 2.128, -40],
      ""armR"": [0.173, 2.354, 40],
      ""legL"": [-0.226, 1.064, -5],
      ""legR"": [0.226, 1.176, 100]
    },
    ""aerial"": {
      ""head"": [-1.037, 2.677, 85, 1.0, 1.0],
      ""torso"": [0.2, 2.1, 65, 1.06, 1.05],
      ""armL"": [-1.044, 2.165, 150],
      ""armR"": [-0.65, 3.011, 130],
      ""legL"": [0.101, 1.889, 95],
      ""legR"": [0.299, 2.311, 105]
    },
    ""hit-react"": {
      ""head"": [-0.755, 2.297, 49, 1.0, 1.0],
      ""torso"": [-0.2, 1.05, 24, 1.06, 1.05],
      ""armL"": [-1.096, 1.915, -40],
      ""armR"": [-0.244, 2.295, -20],
      ""legL"": [-0.413, 0.955, -17.341],
      ""legR"": [0.013, 1.145, 25]
    },
    ""stagger"": {
      ""head"": [-0.476, 2.292, 26, 1.0, 1.0],
      ""torso"": [-0.1, 0.98, 16, 1.06, 1.05],
      ""armL"": [-0.867, 1.962, 25],
      ""armR"": [0.03, 2.219, -10],
      ""legL"": [-0.324, 0.916, -27.012],
      ""legR"": [0.124, 1.044, 27.012]
    },
    ""grapple-start"": {
      ""head"": [0.487, 2.344, -15, 1.0, 1.0],
      ""torso"": [0.25, 1.0, -10, 1.06, 1.05],
      ""armL"": [-0.009, 2.218, 80],
      ""armR"": [0.91, 2.056, 100],
      ""legL"": [0.02, 1.04, -25],
      ""legR"": [0.48, 0.96, 25]
    },
    ""grapple-hold"": {
      ""head"": [-0.04, 2.352, 13, 1.0, 1.0],
      ""torso"": [0.15, 1.0, 8, 1.06, 1.05],
      ""armL"": [-0.473, 2.079, 160],
      ""armR"": [0.451, 2.209, 170],
      ""legL"": [-0.081, 0.968, -24.62],
      ""legR"": [0.381, 1.032, 24.62]
    },
    ""thrown"": {
      ""head"": [-0.682, 1.318, 170, 1.0, 1.0],
      ""torso"": [0.0, 2.5, 150, 1.06, 1.05],
      ""armL"": [-0.174, 1.267, 200],
      ""armR"": [-0.981, 1.733, 160],
      ""legL"": [0.202, 2.383, 170],
      ""legR"": [-0.202, 2.617, 190]
    },
    ""down"": {
      ""head"": [-0.765, 0.3, 95, 1.0, 1.0],
      ""torso"": [0.6, 0.3, 90, 1.06, 1.05],
      ""armL"": [-0.555, -0.166, 70],
      ""armR"": [-0.555, 0.766, 110],
      ""legL"": [0.6, 0.067, 85],
      ""legR"": [0.6, 0.533, 95]
    },
    ""get-up"": {
      ""head"": [0.284, 2.135, -17, 1.0, 1.0],
      ""torso"": [0.0, 0.8, -12, 1.06, 1.05],
      ""armL"": [-0.216, 2.027, 40],
      ""armR"": [0.696, 1.833, 60],
      ""legL"": [-0.228, 0.848, -55],
      ""legR"": [0.228, 0.752, 45]
    },
    ""celebrate"": {
      ""head"": [-0.237, 2.464, 22, 1.0, 1.0],
      ""torso"": [0.0, 1.12, 10, 1.06, 1.05],
      ""armL"": [-0.66, 2.176, 200],
      ""armR"": [0.259, 2.338, 160],
      ""legL"": [-0.23, 1.08, -14],
      ""legR"": [0.23, 1.16, 14]
    },
    ""taunt"": {
      ""head"": [-0.347, 2.491, 29, 1.0, 1.0],
      ""torso"": [0.0, 1.1, 14, 1.113, 1.103],
      ""armL"": [-0.769, 2.158, -25],
      ""armR"": [0.182, 2.395, 150],
      ""legL"": [-0.238, 1.041, -12],
      ""legR"": [0.238, 1.159, 16]
    }
  }
}
";

        public const string Moves = @"{
  // Move = keyframes (pose, frames @60fps, ease, hit, lunge). Fire Pro-style timing: every key SNAPS to its pose
  // and holds it; only root travel (lunge) is smooth. The hit lands at the END of the 1-frame ""hit"" key, then a
  // separate key holds the contact pose. Cumulative hit frame MUST equal MoveCatalog.HitFrame (a test checks).
  // Each move reads as 4-6 drawn frames: anticipation (ready/windup), contact, follow-through, recovery.
  // Grapple poses (grapple-start, lift, grapple-hold, slam) lock the defender to paired frames (PixelGrapplePairs).
  ""moves"": [
    { ""name"": ""Punch"", ""sell"": ""light"", ""keys"": [
        {""pose"": ""ready"", ""frames"": 2, ""ease"": ""snap""},
        {""pose"": ""windup"", ""frames"": 4, ""ease"": ""snap"", ""lunge"": 0.25},
        {""pose"": ""strike"", ""frames"": 1, ""ease"": ""snap"", ""hit"": true},
        {""pose"": ""strike"", ""frames"": 8, ""ease"": ""snap""},
        {""pose"": ""follow"", ""frames"": 4, ""ease"": ""snap""},
        {""pose"": ""recover"", ""frames"": 5, ""ease"": ""snap""},
        {""pose"": ""idle"", ""frames"": 1, ""ease"": ""snap""}
      ] },
    { ""name"": ""Kick"", ""sell"": ""light"", ""keys"": [
        {""pose"": ""ready"", ""frames"": 3, ""ease"": ""snap""},
        {""pose"": ""kick-chamber"", ""frames"": 5, ""ease"": ""snap"", ""lunge"": 0.2},
        {""pose"": ""kick"", ""frames"": 1, ""ease"": ""snap"", ""hit"": true},
        {""pose"": ""kick"", ""frames"": 10, ""ease"": ""snap""},
        {""pose"": ""kick-chamber"", ""frames"": 4, ""ease"": ""snap""},
        {""pose"": ""recover"", ""frames"": 6, ""ease"": ""snap""},
        {""pose"": ""idle"", ""frames"": 1, ""ease"": ""snap""}
      ] },
    { ""name"": ""Clothesline"", ""sell"": ""medium"", ""keys"": [
        {""pose"": ""windup"", ""frames"": 10, ""ease"": ""snap"", ""lunge"": 0.8},
        {""pose"": ""strike"", ""frames"": 1, ""ease"": ""snap"", ""hit"": true},
        {""pose"": ""strike"", ""frames"": 12, ""ease"": ""snap""},
        {""pose"": ""follow"", ""frames"": 6, ""ease"": ""snap""},
        {""pose"": ""recover"", ""frames"": 6, ""ease"": ""snap""},
        {""pose"": ""idle"", ""frames"": 1, ""ease"": ""snap""}
      ] },
    { ""name"": ""Grapple"", ""sell"": ""none"", ""keys"": [
        {""pose"": ""ready"", ""frames"": 2, ""ease"": ""snap""},
        {""pose"": ""windup"", ""frames"": 4, ""ease"": ""snap"", ""lunge"": 0.35},
        {""pose"": ""lockup"", ""frames"": 1, ""ease"": ""snap"", ""hit"": true},
        {""pose"": ""lockup"", ""frames"": 7, ""ease"": ""snap""},
        {""pose"": ""lockup-b"", ""frames"": 6, ""ease"": ""snap"", ""lunge"": 0.12},
        {""pose"": ""lockup"", ""frames"": 6, ""ease"": ""snap"", ""lunge"": -0.1},
        {""pose"": ""lockup-b"", ""frames"": 6, ""ease"": ""snap"", ""lunge"": 0.1},
        {""pose"": ""lockup"", ""frames"": 5, ""ease"": ""snap"", ""lunge"": -0.06},
        {""pose"": ""recover"", ""frames"": 8, ""ease"": ""snap""},
        {""pose"": ""idle"", ""frames"": 1, ""ease"": ""snap""}
      ] },
    { ""name"": ""Slam"", ""sell"": ""slammed"", ""keys"": [
        {""pose"": ""grapple-start"", ""frames"": 8, ""ease"": ""snap"", ""lunge"": 0.4},
        {""pose"": ""lift"", ""frames"": 8, ""ease"": ""snap""},
        {""pose"": ""grapple-hold"", ""frames"": 10, ""ease"": ""snap""},
        {""pose"": ""slam"", ""frames"": 1, ""ease"": ""snap"", ""hit"": true},
        {""pose"": ""slam"", ""frames"": 13, ""ease"": ""snap""},
        {""pose"": ""recover"", ""frames"": 10, ""ease"": ""snap""},
        {""pose"": ""idle"", ""frames"": 1, ""ease"": ""snap""}
      ] },
    { ""name"": ""Dropkick"", ""sell"": ""heavy"", ""keys"": [
        {""pose"": ""ready"", ""frames"": 2, ""ease"": ""snap""},
        {""pose"": ""jump"", ""frames"": 2, ""ease"": ""snap""},
        {""pose"": ""aerial"", ""frames"": 4, ""ease"": ""snap"", ""lunge"": 1.0},
        {""pose"": ""aerial"", ""frames"": 1, ""ease"": ""snap"", ""hit"": true},
        {""pose"": ""aerial"", ""frames"": 7, ""ease"": ""snap""},
        {""pose"": ""down"", ""frames"": 16, ""ease"": ""snap""},
        {""pose"": ""get-up"", ""frames"": 12, ""ease"": ""snap""},
        {""pose"": ""recover"", ""frames"": 8, ""ease"": ""snap""},
        {""pose"": ""idle"", ""frames"": 1, ""ease"": ""snap""}
      ] },
    // Outside the ring (OutsideCatalog). The director scripts the travel (PixelPath); these keys drive the sprites.
    { ""name"": ""Plancha"", ""sell"": ""slammed"", ""keys"": [
        {""pose"": ""ready"", ""frames"": 8, ""ease"": ""snap""},
        {""pose"": ""jump"", ""frames"": 4, ""ease"": ""snap""},
        {""pose"": ""aerial"", ""frames"": 11, ""ease"": ""snap""},
        {""pose"": ""aerial"", ""frames"": 1, ""ease"": ""snap"", ""hit"": true},
        {""pose"": ""down"", ""frames"": 34, ""ease"": ""snap""},
        {""pose"": ""get-up"", ""frames"": 12, ""ease"": ""snap""},
        {""pose"": ""idle"", ""frames"": 1, ""ease"": ""snap""}
      ] },
    { ""name"": ""Floor Strike"", ""sell"": ""medium"", ""keys"": [
        {""pose"": ""ready"", ""frames"": 2, ""ease"": ""snap""},
        {""pose"": ""windup"", ""frames"": 5, ""ease"": ""snap"", ""lunge"": 0.3},
        {""pose"": ""strike"", ""frames"": 1, ""ease"": ""snap"", ""hit"": true},
        {""pose"": ""strike"", ""frames"": 7, ""ease"": ""snap""},
        {""pose"": ""follow"", ""frames"": 4, ""ease"": ""snap""},
        {""pose"": ""recover"", ""frames"": 5, ""ease"": ""snap""},
        {""pose"": ""idle"", ""frames"": 1, ""ease"": ""snap""}
      ] },
    { ""name"": ""Barricade Whip"", ""sell"": ""heavy"", ""keys"": [
        {""pose"": ""lockup"", ""frames"": 8, ""ease"": ""snap"", ""lunge"": 0.3},
        {""pose"": ""windup"", ""frames"": 6, ""ease"": ""snap""},
        {""pose"": ""follow"", ""frames"": 5, ""ease"": ""snap""},
        {""pose"": ""follow"", ""frames"": 1, ""ease"": ""snap"", ""hit"": true},
        {""pose"": ""follow"", ""frames"": 10, ""ease"": ""snap""},
        {""pose"": ""taunt"", ""frames"": 14, ""ease"": ""snap""},
        {""pose"": ""recover"", ""frames"": 6, ""ease"": ""snap""},
        {""pose"": ""idle"", ""frames"": 1, ""ease"": ""snap""}
      ] },
    { ""name"": ""Apron Suplex"", ""sell"": ""slammed"", ""keys"": [
        {""pose"": ""grapple-start"", ""frames"": 8, ""ease"": ""snap"", ""lunge"": 0.3},
        {""pose"": ""lift"", ""frames"": 8, ""ease"": ""snap""},
        {""pose"": ""grapple-hold"", ""frames"": 13, ""ease"": ""snap""},
        {""pose"": ""slam"", ""frames"": 1, ""ease"": ""snap"", ""hit"": true},
        {""pose"": ""slam"", ""frames"": 14, ""ease"": ""snap""},
        {""pose"": ""recover"", ""frames"": 10, ""ease"": ""snap""},
        {""pose"": ""idle"", ""frames"": 1, ""ease"": ""snap""}
      ] },
    { ""name"": ""Taunt"", ""sell"": ""none"", ""keys"": [
        {""pose"": ""taunt"", ""frames"": 11, ""ease"": ""snap""},
        {""pose"": ""celebrate"", ""frames"": 1, ""ease"": ""snap"", ""hit"": true},
        {""pose"": ""celebrate"", ""frames"": 6, ""ease"": ""snap""},
        {""pose"": ""celebrate-b"", ""frames"": 7, ""ease"": ""snap""},
        {""pose"": ""taunt"", ""frames"": 10, ""ease"": ""snap""},
        {""pose"": ""idle"", ""frames"": 10, ""ease"": ""snap""}
      ] },
    { ""name"": ""Finisher"", ""sell"": ""slammed-long"", ""keys"": [
        {""pose"": ""windup"", ""frames"": 10, ""ease"": ""snap""},
        {""pose"": ""grapple-start"", ""frames"": 6, ""ease"": ""snap"", ""lunge"": 0.5},
        {""pose"": ""lift"", ""frames"": 8, ""ease"": ""snap""},
        {""pose"": ""grapple-hold"", ""frames"": 16, ""ease"": ""snap""},
        {""pose"": ""slam"", ""frames"": 1, ""ease"": ""snap"", ""hit"": true},
        {""pose"": ""slam"", ""frames"": 17, ""ease"": ""snap""},
        {""pose"": ""recover"", ""frames"": 12, ""ease"": ""snap""},
        {""pose"": ""idle"", ""frames"": 1, ""ease"": ""snap""}
      ] },
    { ""name"": ""Tag"", ""sell"": ""none"", ""keys"": [
        {""pose"": ""taunt"", ""frames"": 9, ""ease"": ""snap""},
        {""pose"": ""strike"", ""frames"": 1, ""ease"": ""snap"", ""hit"": true},
        {""pose"": ""strike"", ""frames"": 7, ""ease"": ""snap""},
        {""pose"": ""idle"", ""frames"": 8, ""ease"": ""snap""}
      ] },
    { ""name"": ""Cover"", ""sell"": ""none"", ""keys"": [
        {""pose"": ""get-up"", ""frames"": 8, ""ease"": ""snap"", ""lunge"": 0.3},
        {""pose"": ""cover"", ""frames"": 30, ""ease"": ""snap""}
      ] },
    { ""name"": ""Celebrate"", ""sell"": ""none"", ""keys"": [
        {""pose"": ""celebrate"", ""frames"": 20, ""ease"": ""snap""},
        {""pose"": ""celebrate-b"", ""frames"": 20, ""ease"": ""snap""},
        {""pose"": ""taunt"", ""frames"": 12, ""ease"": ""snap""},
        {""pose"": ""celebrate"", ""frames"": 12, ""ease"": ""snap""}
      ] }
  ],
  // Selling: the defender snaps into its hurt pose on the hit frame (held through hit-stop), then staggers in steps.
  ""sells"": [
    { ""name"": ""light"", ""keys"": [
        {""pose"": ""hit-react"", ""frames"": 5, ""ease"": ""snap""},
        {""pose"": ""hit-react-b"", ""frames"": 5, ""ease"": ""snap""},
        {""pose"": ""stagger"", ""frames"": 4, ""ease"": ""snap""},
        {""pose"": ""stagger-b"", ""frames"": 4, ""ease"": ""snap""},
        {""pose"": ""idle"", ""frames"": 6, ""ease"": ""snap""}
      ] },
    { ""name"": ""medium"", ""keys"": [
        {""pose"": ""hit-react"", ""frames"": 6, ""ease"": ""snap""},
        {""pose"": ""hit-react-b"", ""frames"": 6, ""ease"": ""snap""},
        {""pose"": ""stagger"", ""frames"": 5, ""ease"": ""snap""},
        {""pose"": ""stagger-b"", ""frames"": 5, ""ease"": ""snap""},
        {""pose"": ""stagger"", ""frames"": 4, ""ease"": ""snap""},
        {""pose"": ""idle"", ""frames"": 8, ""ease"": ""snap""}
      ] },
    { ""name"": ""heavy"", ""keys"": [
        {""pose"": ""hit-react"", ""frames"": 4, ""ease"": ""snap""},
        {""pose"": ""thrown"", ""frames"": 6, ""ease"": ""snap""},
        {""pose"": ""down"", ""frames"": 30, ""ease"": ""snap""},
        {""pose"": ""all-fours"", ""frames"": 10, ""ease"": ""snap""},
        {""pose"": ""kneel"", ""frames"": 8, ""ease"": ""snap""},
        {""pose"": ""get-up"", ""frames"": 10, ""ease"": ""snap""},
        {""pose"": ""idle"", ""frames"": 8, ""ease"": ""snap""}
      ] },
    { ""name"": ""knockdown"", ""keys"": [
        {""pose"": ""hit-react"", ""frames"": 4, ""ease"": ""snap""},
        {""pose"": ""thrown"", ""frames"": 8, ""ease"": ""snap""},
        {""pose"": ""down"", ""frames"": 58, ""ease"": ""snap""},
        {""pose"": ""seated"", ""frames"": 12, ""ease"": ""snap""},
        {""pose"": ""kneel"", ""frames"": 10, ""ease"": ""snap""},
        {""pose"": ""get-up"", ""frames"": 12, ""ease"": ""snap""},
        {""pose"": ""idle"", ""frames"": 10, ""ease"": ""snap""}
      ] },
    { ""name"": ""slammed"", ""keys"": [
        {""pose"": ""hit-react"", ""frames"": 2, ""ease"": ""snap""},
        {""pose"": ""down"", ""frames"": 48, ""ease"": ""snap""},
        {""pose"": ""seated"", ""frames"": 10, ""ease"": ""snap""},
        {""pose"": ""kneel"", ""frames"": 8, ""ease"": ""snap""},
        {""pose"": ""get-up"", ""frames"": 10, ""ease"": ""snap""},
        {""pose"": ""idle"", ""frames"": 8, ""ease"": ""snap""}
      ] },
    { ""name"": ""slammed-long"", ""keys"": [
        {""pose"": ""hit-react"", ""frames"": 2, ""ease"": ""snap""},
        {""pose"": ""down"", ""frames"": 70, ""ease"": ""snap""},
        {""pose"": ""seated"", ""frames"": 12, ""ease"": ""snap""},
        {""pose"": ""all-fours"", ""frames"": 10, ""ease"": ""snap""},
        {""pose"": ""kneel"", ""frames"": 10, ""ease"": ""snap""},
        {""pose"": ""get-up"", ""frames"": 12, ""ease"": ""snap""},
        {""pose"": ""idle"", ""frames"": 10, ""ease"": ""snap""}
      ] }
  ]
}
";
    }
}
