This folder contains JSON models for two boundaries:

- `ConfigurationRequest`, `SavedConfiguration`, and `SavedConfigurationList` map requests and responses for the backend API.
- The specification classes map the shared `wardrobe-spec.json` recipe loaded by the Unity scene.

Unity's built-in `JsonUtility` serializes and deserializes these models. It uses serialized field names as JSON keys, so keep each model's fields aligned with the corresponding API payload or recipe structure.
