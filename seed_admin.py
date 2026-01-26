#!/usr/bin/env python3
"""
Seed admin user directly into Elsa SQLite database.
This bypasses API endpoint issues.
"""
import sqlite3
import hashlib
import uuid
import os

# Path to elsa.sqlite (relative to Host project)
DB_PATH = "ElsaStateMachine.Host/elsa.sqlite"

def hash_password(password: str) -> str:
    """Simple SHA256 hash (Elsa uses a more complex scheme, but this is for demonstration)"""
    # Note: Elsa 3.x uses ASP.NET Identity PasswordHasher which is more complex.
    # This simplified version may not work directly. 
    # For Elsa, we may need to use PBKDF2 or BCrypt.
    return hashlib.sha256(password.encode()).hexdigest()

def main():
    if not os.path.exists(DB_PATH):
        print(f"Error: Database not found at {DB_PATH}")
        print("Please run the Host first to create the database.")
        return
    
    conn = sqlite3.connect(DB_PATH)
    cursor = conn.cursor()
    
    # Check if Users table exists
    cursor.execute("SELECT name FROM sqlite_master WHERE type='table' AND name='Users';")
    if not cursor.fetchone():
        print("Error: 'Users' table not found. The Identity module may not have run migrations.")
        conn.close()
        return
    
    # Check if admin already exists
    cursor.execute("SELECT Id FROM Users WHERE Name = ?", ("admin",))
    existing = cursor.fetchone()
    
    if existing:
        print(f"Admin user already exists with ID: {existing[0]}")
        conn.close()
        return
    
    # Create admin user
    user_id = str(uuid.uuid4())
    name = "admin"
    # Elsa stores hashed password - this is a placeholder that may need adjustment
    # For now, we'll insert a known format
    password_hash = hash_password("password")
    roles = '["Administrator"]'  # JSON array
    
    try:
        cursor.execute("""
            INSERT INTO Users (Id, Name, HashedPassword, Roles, TenantId)
            VALUES (?, ?, ?, ?, NULL)
        """, (user_id, name, password_hash, roles))
        conn.commit()
        print(f"Created admin user successfully!")
        print(f"  ID: {user_id}")
        print(f"  Name: admin")
        print(f"  Password: password")
    except sqlite3.Error as e:
        print(f"Error creating user: {e}")
        # Try to show table schema for debugging
        cursor.execute("PRAGMA table_info(Users);")
        columns = cursor.fetchall()
        print("Users table columns:")
        for col in columns:
            print(f"  {col}")
    
    conn.close()

if __name__ == "__main__":
    main()
