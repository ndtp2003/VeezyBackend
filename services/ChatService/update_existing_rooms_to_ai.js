// MongoDB script to update existing chat rooms to AI mode
// Run this in MongoDB shell or MongoDB Compass

// Connect to your database
use('ChatService');

// Update all existing chat rooms with Human mode to AI mode
db.ChatRooms.updateMany(
    { "Mode": 1 }, // 1 = Human mode (enum value)
    { 
        $set: { 
            "Mode": 0, // 0 = AI mode (enum value)
            "UpdatedAt": new Date()
        }
    }
);

// Check the results
db.ChatRooms.find({}, { "Name": 1, "Mode": 1, "CreatedByUserId": 1 }).pretty();

console.log("Migration completed: Updated existing chat rooms to AI mode");
