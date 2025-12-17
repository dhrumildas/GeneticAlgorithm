Evolutionary Bee Foraging Simulation
====================================

**Course:** MAT501 - Artificial Intelligence

**Project:** Genetic Algorithm for Autonomous Agents

📌 Project Overview
-------------------

This project simulates the evolution of autonomous foraging agents ("bees") using a **Genetic Algorithm (GA)**. The simulation demonstrates how a population of agents, initially moving randomly, can evolve complex behaviors---such as obstacle avoidance, efficient pathfinding, and resource prioritization---over successive generations without explicit hard-coded instructions.

The simulation runs in the **Unity Engine**, visualizing the learning process as bees attempt to locate flowers, collect nectar, and return it to a central hive while navigating a dynamic, obstacle-filled environment.

🚀 Key Features
---------------

-   **Genetic Algorithm Implementation:** Includes Tournament Selection, Crossover, and Mutation operators.

-   **Sensor-Based Navigation:** Agents utilize raycasting (whiskers) to detect and avoid obstacles in real-time.

-   **Vector-Based Steering:** Movement is determined by a weighted sum of desired vectors (e.g., specific weights for seeking flowers vs. avoiding walls).

-   **Dynamic Environment:** Resources (flowers) are distributed stochastically and respawn periodically to simulate a renewing ecosystem.

-   **Data Analysis:** Automatically exports generation statistics (Best Fitness, Mean Fitness) to CSV for analysis.

🧬 How It Works
---------------

### 1\. The Genome

Each bee acts according to a unique "Genome" (`BeeGenome.cs`), which consists of floating-point genes that determine behavior. The GA optimizes these values over time:

Gene Parameter

Description

wFlower - Attraction strength towards flowers.

wHive - Attraction strength towards the hive (when carrying nectar).

wAvoid - Strength of the repulsion force from obstacles.

wNoise - Randomness factor (exploration vs. exploitation).

senseRange - Distance at which the bee can detect flowers/walls.

turnRate - How quickly the agent can change direction.

speed - Maximum movement speed.

### 2\. The Fitness Function

At the end of each generation, agents are evaluated based on their performance. The fitness function rewards productivity and efficiency while penalizing reckless behavior.

**Formula:**

```
Fitness = (NectarCollected * 10)
        - (Collisions * 2)
        - (TimeTakenToDeposit * 1)
        - (DistanceTravelled * 0.05)

```

-   **Positive Reinforcement:** High reward for depositing nectar.

-   **Negative Reinforcement:** Penalties for crashing into walls, taking too long, or moving inefficiently.

### 3\. The Evolutionary Cycle

1.  **Initialization:** A population of 75 bees is spawned with random genomes.

2.  **Simulation:** Bees run for a fixed duration (default: 20 seconds).

3.  **Selection:** The best performing bees are selected via **Tournament Selection** (`k=3`) and **Elitism** (top 2 persist).

4.  **Reproduction:** New genomes are created via **Crossover** (mixing parents) and **Mutation** (randomly tweaking genes).

5.  **Repeat:** The new generation replaces the old, and the cycle continues for 30 generations.

⚙️ Configuration
----------------

The simulation is controlled via a ScriptableObject configuration file (`BeeGASettings`), allowing for easy tuning of hyperparameters without changing code.

**Default Settings:**

-   **Population Size:** 75

-   **Generation Duration:** 20 seconds

-   **Mutation Rate:** 5% (`0.05`)

-   **Mutation Range:** ±10% (`0.10`)

-   **Elitism Count:** 2

📂 Project Structure
--------------------

-   `Scripts/`

    -   `GameController.cs`: Manages the simulation loop, instantiates agents, and handles the GA pipeline.

    -   `BeeAgent.cs`: The physical agent controller. Handles movement vectors, raycast sensing, and state (Searching/Returning).

    -   `BeeGenome.cs`: Data structure class for holding gene values.

    -   `BeeGASettings.cs`: ScriptableObject definition for global simulation settings.

    -   `Flower.cs`: Simple logic for resource availability and collection.

📊 Data Export
--------------

The simulation automatically runs for a set number of generations (default: 30). Upon completion, a CSV log is generated at: `Application.persistentDataPath/BeeGA_Log.csv`

**CSV Columns:** `generation`, `bestFitness`, `meanFitness`, `mutationRate`, `mutationRange`, `tournamentK`, `elitismCount`, `duration`

🛠️ Installation & Usage
------------------------

1.  Open the project in **Unity 2021.3** or later.

2.  Open the main scene.

3.  Ensure the `GameController` GameObject has the `BeeGASettings` asset assigned.

4.  Press **Play**.

5.  Observe the "Lab Panel" UI for real-time statistics.

**Author:** [Your Name]

**Date:** December 2025
