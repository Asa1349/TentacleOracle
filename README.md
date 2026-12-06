# TentacleOracle

**TentacleOracle** is an intelligent web application designed to eliminate the daily stress of meal planning. The project is currently being transitioned from a classic Windows desktop application—which I developed entirely from scratch—into a modern, cloud-ready **Blazor WebAssembly** architecture.

---

## Core Features

* **Meal Management**: A comprehensive CRUD system (Create, Read, Update, Delete) for managing individual dishes, including metadata such as category, cooking effort, and personal rating.
* **Intelligent Week Planner**: A generation function that provides a 7-day meal plan with a single click.
* **Customization**: The generated suggestions are flexible; users can manually swap or edit specific dishes within the generated list to suit their needs.
* **Full-Stack Development**: Every aspect of this project, including the frontend, backend, and the UI/UX design, is self-developed.

---

## The Selection Algorithm

The heart of the application is a custom selection algorithm that goes beyond simple randomization:

* **Weighted Rating**: Dishes with higher user ratings have a statistically higher probability of being selected. This ensures that favorite meals appear more frequently while maintaining variety.
* **Effort Balancing**: The algorithm accounts for preparation time by limiting high-effort dishes to a maximum of two per week, ensuring the plan remains practical for a busy work week while reserving more complex cooking for the weekend.

---

## Technical Stack & Migration

* **Frontend**: Blazor WebAssembly (.NET)
* **Backend**: ASP.NET Core Web API
* **Design**: Custom CSS and UI components
* **Data Persistence**: SQL Database / Entity Framework Core

> This project serves as a showcase for migrating a self-authored legacy desktop environment to a modern web-based ecosystem, demonstrating proficiency in algorithm design, system architecture, and UI/UX consistency.

---

## Testing

The solution includes unit tests using NUnit and Moq, Razor component tests with bUnit,
and integration tests against an isolated SQLite database in memory. 

## Data storage

In the `Development` environment, the SQLite database, recipe PDFs, and pictures are stored under
`%LOCALAPPDATA%/TentacleOracle/development`, separate from Docker data and the repository. In Docker, the
database and uploaded files are stored together under `/app/storage`: the database in `database/`, PDFs in
`recipe-pdfs/`, and pictures in `recipe-images/`. This container directory is a bind mount to the host
directory selected by `TENTACLE_ORACLE_STORAGE_PATH` in the untracked `.env` file, so the data remains when the
container is replaced. The bind mount is not a backup; loss or deletion of the host data directory can still
result in data loss.

Text recipe versions can contain up to 10 JPG, PNG, or WebP pictures, each up to 10 MB.

---

## Future Roadmap

The FoodOracle is actively being expanded with the following features:

* **Recipe Integration**: Adding detailed cooking instructions and ingredients to each dish.
* **Interactive Dashboard**: A weekly overview featuring drag-and-drop functionality to assign dishes to specific weekdays.
* **Nutrition Scoring**: Categorization based on health metrics, including Low-Carb and High-Protein tags.
* **Automated Shopping List**: Generation of a consolidated shopping list based on the finalized weekly plan.

---

## Intellectual Property and Licensing

**Copyright © Alexandra Pöbl 2026. All rights reserved.**

Please note that this repository is for **demonstration and portfolio purposes only**. The source code, logic, and design are my original intellectual property. No part of this project may be copied, redistributed, or used in other projects without my explicit written permission.
