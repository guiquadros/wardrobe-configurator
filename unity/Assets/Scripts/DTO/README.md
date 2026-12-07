This folder contains `JsonUtility` models for two boundaries:

- `ConfigurationRequest`, `SavedConfiguration`, `SavedConfigurationList`, `SavedConfigurationResponse`, and `ApiError` map the backend API's requests and responses.
- The specification classes map the shared `wardrobe-spec.json` recipe loaded by the Unity scene.

`JsonUtility` uses serialized field names as JSON keys, so keep each model's fields aligned with the corresponding API payload or recipe structure. It ignores unknown keys and leaves missing ones at their default values.
