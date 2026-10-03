# Sistem Dokümantasyon Prensibi (System Documentation Principle)

Whenever you finish building a new system, structure, or major feature, you MUST automatically execute the following two documentation steps before considering your task complete:

1. **System-Specific README:** 
   Check if a `README.md` exists in the newly created system's root folder. If it does not exist, create one. It must explain the specific architecture, classes, and responsibilities of this new system in detail.

2. **Master Integration Guide (`GENERAL_USAGE_README.md`):** 
   Locate or create a `GENERAL_USAGE_README.md` file. 
   - If it exists, analyze the current step-by-step flow and compare it with the new architecture you just built. 
   - Identify what is missing or changed. 
   - Seamlessly integrate the new step-by-step usage instructions into the document, filling the gaps without breaking the old flow. Do not just append; weave the new logic into the existing storyline.
