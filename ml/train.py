# train.py
"""
Training Script - Train on 63 landmark features (21 landmarks × 3 coordinates)
"""

import os
import numpy as np
import pickle
from sklearn.model_selection import train_test_split
from sklearn.preprocessing import LabelEncoder
from sklearn.ensemble import RandomForestClassifier
from sklearn.neural_network import MLPClassifier
from sklearn.metrics import classification_report, accuracy_score
from collections import Counter
import joblib


class GestureTrainer:
    def __init__(self, data_dir="data/collected", model_dir="models"):
        """
        Initialize the gesture trainer
        """
        self.data_dir = data_dir
        self.model_dir = model_dir
        os.makedirs(model_dir, exist_ok=True)
        
        self.X = []
        self.y = []
        self.label_encoder = LabelEncoder()
        self.feature_dim = 63  # 21 landmarks × 3 coordinates
        
        print("Initialized Gesture Trainer")
        print(f"Data directory: {data_dir}")
        print(f"Model directory: {model_dir}")
        print(f"Feature dimension: {self.feature_dim}")
    
    def load_data(self):
        """
        Load all collected data from pickle files
        """
        print("\nLoading data...")
        
        X_list = []
        y_list = []
        skipped_count = 0
        
        # Walk through all label directories
        for label_dir in os.listdir(self.data_dir):
            label_path = os.path.join(self.data_dir, label_dir)
            
            if not os.path.isdir(label_path):
                continue
            
            print(f"Loading label: {label_dir}")
            
            # Load all pickle files in this label directory
            for filename in os.listdir(label_path):
                if filename.endswith('.pkl'):
                    filepath = os.path.join(label_path, filename)
                    
                    try:
                        with open(filepath, 'rb') as f:
                            data = pickle.load(f)
                        
                        # Extract landmarks
                        if 'landmarks' in data:
                            landmarks = data['landmarks']
                        else:
                            print(f"Warning: {filename} has no 'landmarks' key, skipping")
                            skipped_count += 1
                            continue
                        
                        if isinstance(landmarks, list):
                            landmarks = np.array(landmarks)
                        
                        # Check feature dimension
                        if landmarks.shape[0] != self.feature_dim:
                            print(f"Warning: {filename} has {landmarks.shape[0]} features, expected {self.feature_dim}")
                            skipped_count += 1
                            continue
                        
                        X_list.append(landmarks)
                        y_list.append(label_dir)
                        
                    except Exception as e:
                        print(f"Error loading {filepath}: {e}")
                        skipped_count += 1
        
        if not X_list:
            print("No valid data found! Please collect data first using collect.py")
            return False
        
        self.X = np.array(X_list, dtype=np.float32)
        self.y = np.array(y_list)
        
        print(f"\n✅ Loaded {len(self.X)} samples")
        print(f"   Classes: {set(self.y)}")
        print(f"   Class distribution: {Counter(self.y)}")
        print(f"   Feature dimension: {self.X.shape[1]}")
        if skipped_count > 0:
            print(f"   ⚠️ Skipped {skipped_count} files with wrong feature dimension")
        
        return True
    
    def prepare_data(self, test_size=0.2, random_state=42):
        """
        Prepare data for training
        """
        # Encode labels
        self.y_encoded = self.label_encoder.fit_transform(self.y)
        self.num_classes = len(self.label_encoder.classes_)
        
        print(f"\nEncoded {self.num_classes} classes:")
        for i, class_name in enumerate(self.label_encoder.classes_):
            print(f"  {i}: {class_name}")
        
        # Split data
        self.X_train, self.X_test, self.y_train, self.y_test = train_test_split(
            self.X, self.y_encoded, test_size=test_size, random_state=random_state, 
            stratify=self.y_encoded
        )
        
        print(f"\nData split:")
        print(f"  Training samples: {len(self.X_train)}")
        print(f"  Testing samples: {len(self.X_test)}")
        print(f"  Feature dimension: {self.X_train.shape[1]}")
        
        return self.X_train, self.X_test, self.y_train, self.y_test
    
    def train_random_forest(self, n_estimators=100, max_depth=20):
        """
        Train a Random Forest classifier
        """
        print("\n🌲 Training Random Forest Classifier...")
        print(f"   Parameters: n_estimators={n_estimators}, max_depth={max_depth}")
        
        model = RandomForestClassifier(
            n_estimators=n_estimators,
            max_depth=max_depth,
            random_state=42,
            n_jobs=-1
        )
        
        model.fit(self.X_train, self.y_train)
        self.model = model
        self.model_name = "random_forest"
        
        # Evaluate
        self.evaluate_model()
        
        return model
    
    def train_neural_network(self, hidden_layer_sizes=(128, 64, 32), max_iter=1000):
        """
        Train a Neural Network classifier
        """
        print("\n🧠 Training Neural Network Classifier...")
        print(f"   Architecture: {hidden_layer_sizes}")
        
        model = MLPClassifier(
            hidden_layer_sizes=hidden_layer_sizes,
            activation='relu',
            solver='adam',
            max_iter=max_iter,
            random_state=42,
            early_stopping=True,
            validation_fraction=0.1
        )
        
        model.fit(self.X_train, self.y_train)
        self.model = model
        self.model_name = "neural_network"
        
        # Evaluate
        self.evaluate_model()
        
        return model
    
    def evaluate_model(self):
        """Evaluate the trained model"""
        # Make predictions
        y_pred = self.model.predict(self.X_test)
        y_pred_proba = self.model.predict_proba(self.X_test)
        
        # Calculate accuracy
        accuracy = accuracy_score(self.y_test, y_pred)
        
        print(f"\n📊 Model Evaluation ({self.model_name}):")
        print(f"  ✅ Accuracy: {accuracy * 100:.2f}%")
        
        # Per-class accuracy
        print("\nPer-class accuracy:")
        for i, class_name in enumerate(self.label_encoder.classes_):
            class_mask = self.y_test == i
            if np.sum(class_mask) > 0:
                class_acc = np.mean(y_pred[class_mask] == i)
                print(f"  {class_name}: {class_acc*100:.1f}%")
        
        # Detailed classification report
        print("\nClassification Report:")
        print(classification_report(self.y_test, y_pred, 
                                   target_names=self.label_encoder.classes_))
        
        # Save evaluation results
        self.evaluation = {
            'accuracy': accuracy,
            'classification_report': classification_report(self.y_test, y_pred, 
                                                           target_names=self.label_encoder.classes_,
                                                           output_dict=True),
            'num_features': self.X.shape[1],
            'num_classes': self.num_classes
        }
        
        return y_pred
    
    def save_model(self, model_name=None):
        """
        Save the trained model and label encoder
        """
        if model_name is None:
            model_name = self.model_name
        
        model_path = os.path.join(self.model_dir, f'{model_name}_model.pkl')
        encoder_path = os.path.join(self.model_dir, f'{model_name}_encoder.pkl')
        
        # Save model
        joblib.dump(self.model, model_path)
        print(f"✅ Saved model to {model_path}")
        
        # Save label encoder
        joblib.dump(self.label_encoder, encoder_path)
        print(f"✅ Saved label encoder to {encoder_path}")
        
        # Save metadata
        metadata = {
            'model_name': model_name,
            'num_classes': self.num_classes,
            'classes': self.label_encoder.classes_.tolist(),
            'accuracy': self.evaluation['accuracy'],
            'features_per_sample': self.X.shape[1],
            'num_training_samples': len(self.X_train),
            'num_testing_samples': len(self.X_test)
        }
        
        metadata_path = os.path.join(self.model_dir, f'{model_name}_metadata.pkl')
        with open(metadata_path, 'wb') as f:
            pickle.dump(metadata, f)
        print(f"✅ Saved metadata to {metadata_path}")
    
    def load_model(self, model_name='random_forest'):
        """
        Load a trained model
        """
        model_path = os.path.join(self.model_dir, f'{model_name}_model.pkl')
        encoder_path = os.path.join(self.model_dir, f'{model_name}_encoder.pkl')
        
        self.model = joblib.load(model_path)
        self.label_encoder = joblib.load(encoder_path)
        self.model_name = model_name
        
        print(f"✅ Loaded model from {model_path}")
        print(f"✅ Loaded encoder from {encoder_path}")
        
        return self.model


def main():
    """Main function to run training"""
    trainer = GestureTrainer()
    
    # Load data
    if not trainer.load_data():
        print("Please collect data first using collect.py")
        return
    
    # Prepare data
    trainer.prepare_data()
    
    print("\n" + "=" * 60)
    print("TRAINING MODELS")
    print("=" * 60)
    
    # Train multiple models
    models = {}
    
    # 1. Random Forest
    rf_model = trainer.train_random_forest(n_estimators=100, max_depth=20)
    models['random_forest'] = rf_model
    
    # 2. Neural Network
    nn_model = trainer.train_neural_network(hidden_layer_sizes=(128, 64, 32))
    models['neural_network'] = nn_model
    
    print("\n" + "=" * 60)
    print("✅ Training Complete!")
    print("=" * 60)
    
    # Save models
    print("\nSaving models...")
    for model_name in models.keys():
        trainer.model_name = model_name
        trainer.model = models[model_name]
        trainer.save_model(model_name)
    
    print("\n🎉 Model training completed successfully!")
    print(f"📁 Models saved in: {trainer.model_dir}")
    print(f"📊 Features per sample: {trainer.X.shape[1]}")
    print("\n🚀 You can now use the sign language interpreter!")


if __name__ == "__main__":
    main()